namespace Bdaya.Abp.MongoDBMigrator.Operations;

using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;

public class CreateCollectionOperation : MongoMigrationOperation
{
    public required string Name { get; set; }
    public bool IsCapped { get; set; }
    public long? CappedSize { get; set; }
    public long? CappedMax { get; set; }
    public TimeSeriesOptions? TimeSeries { get; set; }
    public CollationDocument? Collation { get; set; }
    public ClusteredIndexOptions? ClusteredIndex { get; set; }
    public bool ChangeStreamPreAndPostImages { get; set; }
    public BsonDocument? Validator { get; set; }
    public ValidationLevel? ValidatorLevel { get; set; }
    public ValidationAction? ValidatorAction { get; set; }
}

public class DropCollectionOperation : MongoMigrationOperation
{
    public required string Name { get; set; }

    public DropCollectionOperation()
    {
        IsDestructiveChange = true;
    }
}

public class RenameCollectionOperation : MongoMigrationOperation
{
    public required string OldName { get; set; }
    public required string NewName { get; set; }
}

public class AlterCollectionValidatorOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public BsonDocument? NewValidator { get; set; }
    public ValidationLevel? NewValidationLevel { get; set; }
    public ValidationAction? NewValidationAction { get; set; }
}

public class AlterCollectionChangeStreamOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public bool Enabled { get; set; }
}

public class AlterCollectionTtlOperation : MongoMigrationOperation
{
    public required string CollectionName { get; set; }
    public int ExpireAfterSeconds { get; set; }
}
