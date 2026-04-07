namespace Bdaya.Abp.MongoDBMigrator.Operations;

using MongoDB.Bson;

/// <summary>
/// Escape hatch: run an arbitrary MongoDB command.
/// </summary>
public class RunCommandOperation : MongoMigrationOperation
{
    public required BsonDocument Command { get; set; }
}
