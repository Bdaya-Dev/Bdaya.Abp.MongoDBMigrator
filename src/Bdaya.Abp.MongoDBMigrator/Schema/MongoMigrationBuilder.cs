namespace Bdaya.Abp.MongoDBMigrator.Schema;

using Bdaya.Abp.MongoDBMigrator.Operations;
using MongoDB.Bson;

/// <summary>
/// Builder that collects migration operations. Used in generated Up()/Down() methods.
/// </summary>
public class MongoMigrationBuilder
{
    private readonly List<MongoMigrationOperation> _operations = [];

    public IReadOnlyList<MongoMigrationOperation> Operations => _operations;

    public void CreateCollection(
        string name,
        bool capped = false,
        long? cappedSize = null,
        long? cappedMax = null,
        TimeSeriesOptions? timeSeries = null,
        CollationDocument? collation = null,
        ClusteredIndexOptions? clusteredIndex = null,
        BsonDocument? validator = null,
        ValidationLevel? validationLevel = null,
        ValidationAction? validationAction = null)
    {
        _operations.Add(new CreateCollectionOperation
        {
            Name = name,
            IsCapped = capped,
            CappedSize = cappedSize,
            CappedMax = cappedMax,
            TimeSeries = timeSeries,
            Collation = collation,
            ClusteredIndex = clusteredIndex,
            Validator = validator,
            ValidatorLevel = validationLevel,
            ValidatorAction = validationAction
        });
    }

    public void DropCollection(string name)
    {
        _operations.Add(new DropCollectionOperation { Name = name });
    }

    public void RenameCollection(string oldName, string newName)
    {
        _operations.Add(new RenameCollectionOperation { OldName = oldName, NewName = newName });
    }

    public void AlterCollectionValidator(
        string collection,
        BsonDocument? validator,
        ValidationLevel? validationLevel = null,
        ValidationAction? validationAction = null)
    {
        _operations.Add(new AlterCollectionValidatorOperation
        {
            CollectionName = collection,
            NewValidator = validator,
            NewValidationLevel = validationLevel,
            NewValidationAction = validationAction
        });
    }

    public void AlterCollectionChangeStream(string collection, bool enabled)
    {
        _operations.Add(new AlterCollectionChangeStreamOperation
        {
            CollectionName = collection,
            Enabled = enabled
        });
    }

    public void AlterCollectionTtl(string collection, int expireAfterSeconds)
    {
        _operations.Add(new AlterCollectionTtlOperation
        {
            CollectionName = collection,
            ExpireAfterSeconds = expireAfterSeconds
        });
    }

    public void CreateIndex(
        string collection,
        string name,
        BsonDocument keys,
        bool unique = false,
        bool sparse = false,
        int? expireAfterSeconds = null,
        BsonDocument? partialFilter = null,
        CollationDocument? collation = null,
        bool hidden = false,
        BsonDocument? wildcardProjection = null)
    {
        _operations.Add(new CreateIndexOperation
        {
            CollectionName = collection,
            IndexName = name,
            KeySpec = keys,
            IsUnique = unique,
            IsSparse = sparse,
            ExpireAfterSeconds = expireAfterSeconds,
            PartialFilterExpression = partialFilter,
            Collation = collation,
            IsHidden = hidden,
            WildcardProjection = wildcardProjection
        });
    }

    public void DropIndex(string collection, string name)
    {
        _operations.Add(new DropIndexOperation
        {
            CollectionName = collection,
            IndexName = name
        });
    }

    public void AlterIndex(
        string collection,
        string name,
        bool? hidden = null,
        int? expireAfterSeconds = null)
    {
        _operations.Add(new AlterIndexOperation
        {
            CollectionName = collection,
            IndexName = name,
            Hidden = hidden,
            ExpireAfterSeconds = expireAfterSeconds
        });
    }

    public void RunCommand(BsonDocument command)
    {
        _operations.Add(new RunCommandOperation { Command = command });
    }
}
