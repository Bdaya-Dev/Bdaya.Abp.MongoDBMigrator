namespace Bdaya.Abp.MongoDBMigrator;

/// <summary>
/// Represents a migration that has not yet been applied (returned by dry-run).
/// </summary>
public record PendingMigration(int Version, string Name, MigrationDirection Direction);

public enum MigrationDirection
{
    Up,
    Down
}
