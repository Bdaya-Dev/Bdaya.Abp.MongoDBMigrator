namespace Bdaya.Abp.MongoDBMigrator;

/// <summary>
/// Configuration options for the migration runner behavior.
/// </summary>
public class MongoDbMigratorOptions
{
    public MigratorBehavior Behavior { get; set; } = MigratorBehavior.Up;

    /// <summary>
    /// If set, only contexts with these IDs will be migrated.
    /// </summary>
    public List<string>? ContextIds { get; set; }

    /// <summary>
    /// Target version when <see cref="Behavior"/> is <see cref="MigratorBehavior.Version"/>.
    /// </summary>
    public int? Version { get; set; }

    /// <summary>
    /// When true, <see cref="IMongoDbMigrator.GetPendingMigrations"/> returns pending migrations
    /// without executing them.
    /// </summary>
    public bool DryRun { get; set; }
}
