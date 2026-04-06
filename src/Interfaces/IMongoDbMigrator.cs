namespace Bdaya.Abp.MongoDBMigrator;

/// <summary>
/// Orchestrates running migrations against <see cref="IMigratableMongoDbContext"/> instances.
/// </summary>
public interface IMongoDbMigrator
{
    /// <summary>
    /// Apply all pending migrations (upgrade to latest).
    /// </summary>
    Task UpgradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Roll back the most recent migration.
    /// </summary>
    Task DowngradeDatabase(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Migrate to an exact version (up or down as needed).
    /// </summary>
    Task UpdateDatabaseToVersion(
        IMigratableMongoDbContext context,
        int version,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Run migration behavior determined by <see cref="MongoDbMigratorOptions"/>.
    /// </summary>
    Task MigrateFromConfig(
        IEnumerable<IMigratableMongoDbContext> contexts,
        CancellationToken cancellationToken = default
    );

    /// <inheritdoc cref="MigrateFromConfig(IEnumerable{IMigratableMongoDbContext}, CancellationToken)"/>
    Task MigrateFromConfig(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Returns migrations that would be applied without executing them.
    /// </summary>
    Task<IReadOnlyList<PendingMigration>> GetPendingMigrations(
        IMigratableMongoDbContext context,
        CancellationToken cancellationToken = default
    );
}
