namespace Bdaya.Abp.MongoDBMigrator.Operations;

/// <summary>
/// Base class for all MongoDB migration operations.
/// </summary>
public abstract class MongoMigrationOperation
{
    /// <summary>
    /// Indicates whether this operation is destructive (data loss possible).
    /// </summary>
    public bool IsDestructiveChange { get; set; }
}
