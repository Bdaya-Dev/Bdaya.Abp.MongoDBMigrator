namespace Bdaya.Abp.MongoDBMigrator.Operations;

using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;

public class CreateIndexOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public required string IndexName { get; set; }
    public BsonDocument KeySpec { get; set; } = new();
    public bool IsUnique { get; set; }
    public bool IsSparse { get; set; }
    public int? ExpireAfterSeconds { get; set; }
    public BsonDocument? PartialFilterExpression { get; set; }
    public CollationDocument? Collation { get; set; }
    public bool IsHidden { get; set; }
    public BsonDocument? WildcardProjection { get; set; }
}

public class DropIndexOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public required string IndexName { get; set; }
}

public class AlterIndexOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public required string IndexName { get; set; }
    public bool? Hidden { get; set; }
    public int? ExpireAfterSeconds { get; set; }
}
