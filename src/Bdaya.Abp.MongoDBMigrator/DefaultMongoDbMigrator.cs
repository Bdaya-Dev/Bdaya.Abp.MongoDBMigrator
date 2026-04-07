namespace Bdaya.Abp.MongoDBMigrator;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.Linq;

/// <summary>
/// Default implementation of <see cref="IMongoDbMigrator"/>.
/// Runs BeforeExecute (non-tx) then Execute (tx) per migration, with history tracking.
/// Validates migration chains at execution time (detects gaps, duplicates).
/// </summary>
public class DefaultMongoDbMigrator(
    ILogger<DefaultMongoDbMigrator> logger,
    IEnumerable<IMongoDbMigration> allMigrations,
    IOptions<MongoDbMigratorOptions> config
) : IMongoDbMigrator
{
    private readonly MongoDbMigratorOptions _config = config.Value;

    private IEnumerable<IMongoDbMigration> MigrationsFor(Type contextType) =>
        allMigrations.Where(x => x.ContextType.IsAssignableFrom(contextType));

    private List<IMongoDbMigration> ValidatedMigrationsFor(Type contextType)
    {
        var migrations = MigrationsFor(contextType).OrderBy(x => x.Version).ToList();

        // Check for duplicates
        var duplicates = migrations.GroupBy(x => x.Version).Where(g => g.Count() > 1).ToList();
        if (duplicates.Count > 0)
        {
            var dups = string.Join(", ", duplicates.Select(g => g.Key));
            throw new InvalidOperationException(
                $"Duplicate migration versions detected for context '{contextType.Name}': {dups}"
            );
        }

        // Check for gaps
        if (migrations.Count > 0)
        {
            var expectedStart = migrations[0].Version;
            for (var i = 0; i < migrations.Count; i++)
            {
                if (migrations[i].Version != expectedStart + i)
                {
                    throw new InvalidOperationException(
                        $"Migration version gap detected for context '{contextType.Name}': "
                            + $"expected version {expectedStart + i} but found {migrations[i].Version}"
                    );
                }
            }
        }

        return migrations;
    }

    public async Task MigrateFromConfig(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    )
    {
        var contextIds = _config.ContextIds;
        if (contextIds is { Count: > 0 } && !contextIds.Contains(context.ContextId))
            return;

        switch (_config.Behavior)
        {
            case MigratorBehavior.Down:
                await DowngradeDatabase(context, cancellationToken);
                break;
            case MigratorBehavior.Up:
                await UpgradeDatabase(context, cancellationToken);
                break;
            case MigratorBehavior.Version:
                if (!_config.Version.HasValue)
                    throw new ArgumentException("Version must be set when Behavior is Version");
                await UpdateDatabaseToVersion(context, _config.Version.Value, cancellationToken);
                break;
            default:
                throw new NotImplementedException($"Unknown behavior: {_config.Behavior}");
        }
    }

    public async Task MigrateFromConfig(
        IEnumerable<IMigratableMongoDbContext> contexts,
        CancellationToken cancellationToken = default
    )
    {
        foreach (var ctx in contexts)
            await MigrateFromConfig(ctx, cancellationToken);
    }

    public async Task<IReadOnlyList<PendingMigration>> GetPendingMigrations(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    )
    {
        var currentVersion = await GetCurrentVersion(context, cancellationToken);
        var migrations = ValidatedMigrationsFor(context.GetType());

        return migrations
            .Where(m => m.Version > currentVersion)
            .OrderBy(m => m.Version)
            .Select(m => new PendingMigration(m.Version, m.Name, MigrationDirection.Up))
            .ToList();
    }

    public async Task UpgradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    )
    {
        var contextId = context.ContextId;
        var currentVersion = await GetCurrentVersion(context, cancellationToken);

        logger.LogInformation(
            "Upgrading {ContextId} from version {CurrentVersion} to latest",
            contextId,
            currentVersion
        );

        using var session = await context.Database.Client.StartSessionAsync(
            cancellationToken: cancellationToken
        );

        await DoUpgrade(context, session, currentVersion, targetVersion: null, cancellationToken);
    }

    public async Task DowngradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    )
    {
        var contextId = context.ContextId;
        var currentVersion = await GetCurrentVersion(context, cancellationToken);

        if (currentVersion < 0)
        {
            logger.LogInformation("Nothing to downgrade for {ContextId}", contextId);
            return;
        }

        var migration = ValidatedMigrationsFor(context.GetType())
            .FirstOrDefault(m => m.Version == currentVersion);

        if (migration is null)
        {
            logger.LogWarning(
                "No migration found at version {Version} for {ContextId}",
                currentVersion,
                contextId
            );
            return;
        }

        logger.LogInformation(
            "Downgrading {ContextId} from version {FromVersion} ({MigrationName})",
            contextId,
            currentVersion,
            migration.Name
        );

        using var session = await context.Database.Client.StartSessionAsync(
            cancellationToken: cancellationToken
        );

        await ExecuteDownMigration(context, session, migration, cancellationToken);

        logger.LogInformation(
            "Downgraded {ContextId} to version {ToVersion}",
            contextId,
            currentVersion - 1
        );
    }

    public async Task UpdateDatabaseToVersion(
        IMigratableMongoDbContext context,
        int version,
        CancellationToken cancellationToken = default
    )
    {
        var contextId = context.ContextId;
        var currentVersion = await GetCurrentVersion(context, cancellationToken);

        if (version == currentVersion)
        {
            logger.LogInformation("{ContextId} already at version {Version}", contextId, version);
            return;
        }

        using var session = await context.Database.Client.StartSessionAsync(
            cancellationToken: cancellationToken
        );

        if (version > currentVersion)
        {
            logger.LogInformation(
                "Upgrading {ContextId} from {FromVersion} to {ToVersion}",
                contextId,
                currentVersion,
                version
            );

            await DoUpgrade(context, session, currentVersion, version, cancellationToken);
        }
        else
        {
            logger.LogInformation(
                "Downgrading {ContextId} from {FromVersion} to {ToVersion}",
                contextId,
                currentVersion,
                version
            );

            var migrations = ValidatedMigrationsFor(context.GetType())
                .Where(m => m.Version <= currentVersion && m.Version > version)
                .OrderByDescending(m => m.Version)
                .ToList();

            if (migrations.Count == 0)
            {
                logger.LogWarning("No migrations found for downgrade range");
                return;
            }

            foreach (var migration in migrations)
            {
                await ExecuteDownMigration(context, session, migration, cancellationToken);
            }

            logger.LogInformation(
                "Downgraded {ContextId} to version {ToVersion}",
                contextId,
                version
            );
        }
    }

    // --- Private helpers ---

    private async Task<int> GetCurrentVersion(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken
    )
    {
        var contextId = context.ContextId;
        var latest = await context
            .MigrationHistory.AsQueryable()
            .Where(x => x.ContextId == contextId && x.State == "Success")
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken: cancellationToken);
        return latest?.Version ?? -1;
    }

    private async Task DoUpgrade(
        IMigratableMongoDbContext context,
        IClientSessionHandle session,
        int currentVersion,
        int? targetVersion,
        CancellationToken cancellationToken
    )
    {
        var migrations = ValidatedMigrationsFor(context.GetType())
            .Where(m =>
                m.Version > currentVersion
                && (!targetVersion.HasValue || m.Version <= targetVersion.Value)
            )
            .OrderBy(m => m.Version)
            .ToList();

        if (migrations.Count == 0)
        {
            logger.LogInformation("No pending migrations for {ContextId}", context.ContextId);
            return;
        }

        logger.LogInformation(
            "Applying {Count} migration(s) to {ContextId}: {Versions}",
            migrations.Count,
            context.ContextId,
            string.Join(", ", migrations.Select(m => $"V{m.Version}:{m.Name}"))
        );

        foreach (var migration in migrations)
        {
            await ExecuteUpMigration(context, session, migration, cancellationToken);
        }

        logger.LogInformation(
            "Upgraded {ContextId} to version {ToVersion}",
            context.ContextId,
            migrations[^1].Version
        );
    }

    private async Task ExecuteUpMigration(
        IMigratableMongoDbContext context,
        IClientSessionHandle session,
        IMongoDbMigration migration,
        CancellationToken cancellationToken
    )
    {
        var contextId = context.ContextId;
        logger.LogInformation(
            "Applying V{Version} ({Name}) to {ContextId}",
            migration.Version,
            migration.Name,
            contextId
        );

        try
        {
            // Phase 1: BeforeExecute — non-transactional (DDL ops like indexes)
            await migration.BeforeExecute(context, session);

            // Phase 2: Execute + history insert — transactional
            session.StartTransaction();

            await migration.Execute(context, session);

            await context.MigrationHistory.InsertOneAsync(
                session,
                new MigrationHistoryEntry
                {
                    Id = $"{contextId}_V{migration.Version}",
                    ContextId = contextId,
                    Version = migration.Version,
                    Name = migration.Name,
                    AppliedAt = DateTime.UtcNow,
                    State = "Success"
                },
                cancellationToken: cancellationToken
            );

            await session.CommitTransactionAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            if (session.IsInTransaction)
                await session.AbortTransactionAsync(cancellationToken);

            logger.LogError(
                ex,
                "Migration V{Version} ({Name}) failed for {ContextId}",
                migration.Version,
                migration.Name,
                contextId
            );
            throw;
        }
    }

    private async Task ExecuteDownMigration(
        IMigratableMongoDbContext context,
        IClientSessionHandle session,
        IMongoDbMigration migration,
        CancellationToken cancellationToken
    )
    {
        var contextId = context.ContextId;
        logger.LogInformation(
            "Rolling back V{Version} ({Name}) from {ContextId}",
            migration.Version,
            migration.Name,
            contextId
        );

        try
        {
            // Phase 1: RollbackBeforeExecute — non-transactional
            await migration.RollbackBeforeExecute(context, session);

            // Phase 2: Rollback + history delete — transactional
            session.StartTransaction();

            await migration.Rollback(context, session);

            await context.MigrationHistory.DeleteOneAsync(
                session,
                x => x.ContextId == contextId && x.Version == migration.Version,
                cancellationToken: cancellationToken
            );

            await session.CommitTransactionAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            if (session.IsInTransaction)
                await session.AbortTransactionAsync(cancellationToken);

            logger.LogError(
                ex,
                "Rollback V{Version} ({Name}) failed for {ContextId}",
                migration.Version,
                migration.Name,
                contextId
            );
            throw;
        }
    }
}
