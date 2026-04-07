namespace Bdaya.Abp.MongoDBMigrator.Schema;

using MongoDB.Bson;

public class MongoIndexModel
{
    public required string Name { get; set; }
    public BsonDocument KeySpec { get; set; } = new();
    public bool IsUnique { get; set; }
    public bool IsSparse { get; set; }
    public int? ExpireAfterSeconds { get; set; }
    public BsonDocument? PartialFilterExpression { get; set; }
    public CollationDocument? Collation { get; set; }
    public bool IsHidden { get; set; }
    public BsonDocument? WildcardProjection { get; set; }
}

public enum IndexDirection
{
    Ascending = 1,
    Descending = -1,
    Hashed = 0,  // represented as "hashed" in BSON
    Text = 10    // represented as "text" in BSON
}
