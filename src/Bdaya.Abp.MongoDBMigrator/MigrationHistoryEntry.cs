namespace Bdaya.Abp.MongoDBMigrator;

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

/// <summary>
/// Tracks which migrations have been applied. Plain POCO — no ABP Entity dependency.
/// </summary>
public class MigrationHistoryEntry
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = null!;

    public required string ContextId { get; set; }
    public required int Version { get; set; }
    public required string Name { get; set; }
    public required DateTime AppliedAt { get; set; }

    /// <summary>
    /// "Success" or "Failed". Tracks execution outcome.
    /// </summary>
    public required string State { get; set; }
}
