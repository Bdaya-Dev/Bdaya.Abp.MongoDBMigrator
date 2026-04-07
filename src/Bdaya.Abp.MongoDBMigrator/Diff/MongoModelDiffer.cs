namespace Bdaya.Abp.MongoDBMigrator.Diff;

using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;

public interface IMongoModelDiffer
{
    bool HasDifferences(MongoDbSchemaModel? source, MongoDbSchemaModel? target);
    IReadOnlyList<MongoMigrationOperation> GetDifferences(MongoDbSchemaModel? source, MongoDbSchemaModel? target);
}

public class MongoModelDiffer : IMongoModelDiffer
{
    private readonly List<string> _warnings = [];
    
    public IReadOnlyList<string> Warnings => _warnings;

    public bool HasDifferences(MongoDbSchemaModel? source, MongoDbSchemaModel? target)
    {
        return GetDifferences(source, target).Count > 0;
    }

    public IReadOnlyList<MongoMigrationOperation> GetDifferences(MongoDbSchemaModel? source, MongoDbSchemaModel? target)
    {
        _warnings.Clear();
        var operations = new List<MongoMigrationOperation>();

        var sourceCollections = source?.Collections ?? [];
        var targetCollections = target?.Collections ?? [];

        var sourceByName = sourceCollections.ToDictionary(c => c.Name);
        var targetByName = targetCollections.ToDictionary(c => c.Name);

        // 1. Find added collections (in target but not in source)
        foreach (var target_coll in targetCollections)
        {
            if (!sourceByName.ContainsKey(target_coll.Name))
            {
                operations.AddRange(CreateCollectionOperations(target_coll));
            }
        }

        // 2. Find modified collections (in both)
        foreach (var target_coll in targetCollections)
        {
            if (sourceByName.TryGetValue(target_coll.Name, out var source_coll))
            {
                operations.AddRange(DiffCollection(source_coll, target_coll));
            }
        }

        // 3. Find removed collections (in source but not in target)
        foreach (var source_coll in sourceCollections)
        {
            if (!targetByName.ContainsKey(source_coll.Name))
            {
                operations.Add(new DropCollectionOperation { Name = source_coll.Name });
            }
        }

        return SortOperations(operations);
    }

    private List<MongoMigrationOperation> CreateCollectionOperations(MongoCollectionModel collection)
    {
        var ops = new List<MongoMigrationOperation>();

        ops.Add(new CreateCollectionOperation
        {
            Name = collection.Name,
            IsCapped = collection.IsCapped,
            CappedSize = collection.CappedSize,
            CappedMax = collection.CappedMax,
            TimeSeries = collection.TimeSeries,
            Collation = collection.Collation,
            ClusteredIndex = collection.ClusteredIndex,
            Validator = collection.Validator,
            ValidatorLevel = collection.ValidationLevel != ValidationLevel.Off ? collection.ValidationLevel : null,
            ValidatorAction = collection.ValidationAction
        });

        // Create all indexes for the new collection
        foreach (var index in collection.Indexes)
        {
            ops.Add(CreateIndexOperationFromModel(collection.Name, index));
        }

        return ops;
    }

    private List<MongoMigrationOperation> DiffCollection(MongoCollectionModel source, MongoCollectionModel target)
    {
        var ops = new List<MongoMigrationOperation>();

        // Check immutable properties — can only warn, not change
        if (source.IsCapped != target.IsCapped)
        {
            _warnings.Add($"Collection '{source.Name}': Cannot change capped status after creation. " +
                          "Drop and recreate the collection manually if needed.");
        }
        else if (source.IsCapped && target.IsCapped)
        {
            if (source.CappedSize != target.CappedSize || source.CappedMax != target.CappedMax)
            {
                _warnings.Add($"Collection '{source.Name}': Cannot change capped size/max after creation.");
            }
        }

        if (!TimeSeriesEqual(source.TimeSeries, target.TimeSeries))
        {
            _warnings.Add($"Collection '{source.Name}': Time series settings are immutable after creation. " +
                          "Drop and recreate the collection manually if needed.");
        }

        if (!ClusteredIndexEqual(source.ClusteredIndex, target.ClusteredIndex))
        {
            _warnings.Add($"Collection '{source.Name}': Clustered index is immutable after creation.");
        }

        // Validator changes (supported via collMod)
        if (!BsonDocumentEqual(source.Validator, target.Validator) ||
            source.ValidationLevel != target.ValidationLevel ||
            source.ValidationAction != target.ValidationAction)
        {
            ops.Add(new AlterCollectionValidatorOperation
            {
                CollectionName = source.Name,
                NewValidator = target.Validator,
                NewValidationLevel = target.ValidationLevel,
                NewValidationAction = target.ValidationAction
            });
        }

        // ChangeStream pre/post images
        if (source.ChangeStreamPreAndPostImages != target.ChangeStreamPreAndPostImages)
        {
            ops.Add(new AlterCollectionChangeStreamOperation
            {
                CollectionName = source.Name,
                Enabled = target.ChangeStreamPreAndPostImages
            });
        }

        // Diff indexes
        ops.AddRange(DiffIndexes(source.Name, source.Indexes, target.Indexes));

        return ops;
    }

    private List<MongoMigrationOperation> DiffIndexes(
        string collectionName,
        List<MongoIndexModel> sourceIndexes,
        List<MongoIndexModel> targetIndexes)
    {
        var ops = new List<MongoMigrationOperation>();

        var sourceByName = sourceIndexes.ToDictionary(i => i.Name);
        var targetByName = targetIndexes.ToDictionary(i => i.Name);

        // Added indexes
        foreach (var target_idx in targetIndexes)
        {
            if (!sourceByName.ContainsKey(target_idx.Name))
            {
                ops.Add(CreateIndexOperationFromModel(collectionName, target_idx));
            }
        }

        // Modified indexes
        foreach (var target_idx in targetIndexes)
        {
            if (sourceByName.TryGetValue(target_idx.Name, out var source_idx))
            {
                ops.AddRange(DiffIndex(collectionName, source_idx, target_idx));
            }
        }

        // Removed indexes
        foreach (var source_idx in sourceIndexes)
        {
            if (!targetByName.ContainsKey(source_idx.Name))
            {
                ops.Add(new DropIndexOperation
                {
                    CollectionName = collectionName,
                    IndexName = source_idx.Name
                });
            }
        }

        return ops;
    }

    private List<MongoMigrationOperation> DiffIndex(
        string collectionName,
        MongoIndexModel source,
        MongoIndexModel target)
    {
        var ops = new List<MongoMigrationOperation>();

        // Check if immutable properties changed (requires drop + recreate)
        bool requiresRecreate =
            !BsonDocumentEqual(source.KeySpec, target.KeySpec) ||
            source.IsUnique != target.IsUnique ||
            source.IsSparse != target.IsSparse ||
            !BsonDocumentEqual(source.PartialFilterExpression, target.PartialFilterExpression) ||
            !CollationEqual(source.Collation, target.Collation) ||
            !BsonDocumentEqual(source.WildcardProjection, target.WildcardProjection);

        if (requiresRecreate)
        {
            ops.Add(new DropIndexOperation
            {
                CollectionName = collectionName,
                IndexName = source.Name
            });
            ops.Add(CreateIndexOperationFromModel(collectionName, target));
            return ops;
        }

        // Check mutable properties (can be changed via collMod)
        bool? hiddenChange = source.IsHidden != target.IsHidden ? target.IsHidden : null;
        int? ttlChange = source.ExpireAfterSeconds != target.ExpireAfterSeconds ? target.ExpireAfterSeconds : null;

        if (hiddenChange.HasValue || ttlChange.HasValue)
        {
            ops.Add(new AlterIndexOperation
            {
                CollectionName = collectionName,
                IndexName = source.Name,
                Hidden = hiddenChange,
                ExpireAfterSeconds = ttlChange
            });
        }

        return ops;
    }

    private static CreateIndexOperation CreateIndexOperationFromModel(string collectionName, MongoIndexModel index)
    {
        return new CreateIndexOperation
        {
            CollectionName = collectionName,
            IndexName = index.Name,
            KeySpec = index.KeySpec.DeepClone().AsBsonDocument,
            IsUnique = index.IsUnique,
            IsSparse = index.IsSparse,
            ExpireAfterSeconds = index.ExpireAfterSeconds,
            PartialFilterExpression = index.PartialFilterExpression?.DeepClone().AsBsonDocument,
            Collation = index.Collation,
            IsHidden = index.IsHidden,
            WildcardProjection = index.WildcardProjection?.DeepClone().AsBsonDocument
        };
    }

    private static IReadOnlyList<MongoMigrationOperation> SortOperations(List<MongoMigrationOperation> operations)
    {
        // Sort order for safety:
        // 1. CreateCollectionOperation
        // 2. DropIndexOperation
        // 3. AlterCollectionValidatorOperation
        // 4. AlterCollectionChangeStreamOperation
        // 5. AlterCollectionTtlOperation
        // 6. CreateIndexOperation
        // 7. AlterIndexOperation
        // 8. RenameCollectionOperation
        // 9. DropCollectionOperation
        // 10. RunCommandOperation
        return operations.OrderBy(GetOperationSortOrder).ToList();
    }

    private static int GetOperationSortOrder(MongoMigrationOperation op) => op switch
    {
        CreateCollectionOperation => 0,
        DropIndexOperation => 1,
        AlterCollectionValidatorOperation => 2,
        AlterCollectionChangeStreamOperation => 3,
        AlterCollectionTtlOperation => 4,
        CreateIndexOperation => 5,
        AlterIndexOperation => 6,
        RenameCollectionOperation => 7,
        DropCollectionOperation => 8,
        RunCommandOperation => 9,
        _ => 10
    };

    // Comparison helpers

    private static bool BsonDocumentEqual(BsonDocument? a, BsonDocument? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return a.Equals(b);
    }

    private static bool TimeSeriesEqual(TimeSeriesOptions? a, TimeSeriesOptions? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return a.TimeField == b.TimeField &&
               a.MetaField == b.MetaField &&
               a.Granularity == b.Granularity &&
               a.BucketMaxSpanSeconds == b.BucketMaxSpanSeconds &&
               a.BucketRoundingSeconds == b.BucketRoundingSeconds;
    }

    private static bool ClusteredIndexEqual(ClusteredIndexOptions? a, ClusteredIndexOptions? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return BsonDocumentEqual(a.Key, b.Key) &&
               a.Unique == b.Unique &&
               a.Name == b.Name;
    }

    private static bool CollationEqual(CollationDocument? a, CollationDocument? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return a.Locale == b.Locale &&
               a.Strength == b.Strength &&
               a.CaseLevel == b.CaseLevel &&
               a.CaseFirst == b.CaseFirst &&
               a.NumericOrdering == b.NumericOrdering &&
               a.Alternate == b.Alternate &&
               a.MaxVariable == b.MaxVariable &&
               a.Backwards == b.Backwards;
    }
}
