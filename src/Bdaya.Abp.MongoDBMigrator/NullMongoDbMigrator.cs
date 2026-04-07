namespace Bdaya.Abp.MongoDBMigrator;

/// <summary>
/// No-op migrator for when no real migrations are registered.
/// </summary>
public class NullMongoDbMigrator : IMongoDbMigrator
{
    public Task DowngradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task MigrateFromConfig(
        IEnumerable<IMigratableMongoDbContext> contexts,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task MigrateFromConfig(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task UpdateDatabaseToVersion(
        IMigratableMongoDbContext context,
        int version,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task UpgradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task<IReadOnlyList<PendingMigration>> GetPendingMigrations(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    ) => Task.FromResult<IReadOnlyList<PendingMigration>>(Array.Empty<PendingMigration>());
}
