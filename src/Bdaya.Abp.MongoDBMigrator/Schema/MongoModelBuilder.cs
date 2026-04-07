namespace Bdaya.Abp.MongoDBMigrator.Schema;

using MongoDB.Bson;

public class MongoModelBuilder
{
    private readonly List<MongoCollectionModel> _collections = [];

    public CollectionBuilder Collection(string name)
    {
        var model = new MongoCollectionModel { Name = name };
        _collections.Add(model);
        return new CollectionBuilder(model);
    }

    public CollectionBuilder Collection(string name, Action<CollectionBuilder> configure)
    {
        var builder = Collection(name);
        configure(builder);
        return builder;
    }

    public MongoDbSchemaModel Build()
    {
        return new MongoDbSchemaModel { Collections = [.. _collections] };
    }
}

public class CollectionBuilder
{
    private readonly MongoCollectionModel _model;

    internal CollectionBuilder(MongoCollectionModel model) => _model = model;

    public CollectionBuilder IsCapped(long size, long? max = null)
    {
        _model.IsCapped = true;
        _model.CappedSize = size;
        _model.CappedMax = max;
        return this;
    }

    public CollectionBuilder HasTimeSeries(string timeField, string? metaField = null, TimeSeriesGranularity granularity = TimeSeriesGranularity.Seconds)
    {
        _model.TimeSeries = new TimeSeriesOptions
        {
            TimeField = timeField,
            MetaField = metaField,
            Granularity = granularity
        };
        return this;
    }

    public CollectionBuilder HasCollation(string locale, int strength = 3)
    {
        _model.Collation = new CollationDocument { Locale = locale, Strength = strength };
        return this;
    }

    public CollectionBuilder HasClusteredIndex(string? name = null)
    {
        _model.ClusteredIndex = new ClusteredIndexOptions { Name = name };
        return this;
    }

    public CollectionBuilder HasChangeStreamPreAndPostImages(bool enabled = true)
    {
        _model.ChangeStreamPreAndPostImages = enabled;
        return this;
    }

    public CollectionBuilder HasValidator(BsonDocument jsonSchema, ValidationLevel level = ValidationLevel.Strict, ValidationAction action = ValidationAction.Error)
    {
        _model.Validator = jsonSchema;
        _model.ValidationLevel = level;
        _model.ValidationAction = action;
        return this;
    }

    public CollectionBuilder HasValidationLevel(ValidationLevel level)
    {
        _model.ValidationLevel = level;
        return this;
    }

    public CollectionBuilder HasValidationAction(ValidationAction action)
    {
        _model.ValidationAction = action;
        return this;
    }

    public IndexBuilder HasIndex(string name)
    {
        var index = new MongoIndexModel { Name = name };
        _model.Indexes.Add(index);
        return new IndexBuilder(index);
    }

    public IndexBuilder HasIndex(string name, Action<IndexBuilder> configure)
    {
        var builder = HasIndex(name);
        configure(builder);
        return builder;
    }
}

public class IndexBuilder
{
    private readonly MongoIndexModel _model;

    internal IndexBuilder(MongoIndexModel model) => _model = model;

    public IndexBuilder Key(string field, IndexDirection direction = IndexDirection.Ascending)
    {
        BsonValue dirValue = direction switch
        {
            IndexDirection.Ascending => 1,
            IndexDirection.Descending => -1,
            IndexDirection.Hashed => "hashed",
            IndexDirection.Text => "text",
            _ => 1
        };
        _model.KeySpec[field] = dirValue;
        return this;
    }

    public IndexBuilder IsUnique(bool unique = true)
    {
        _model.IsUnique = unique;
        return this;
    }

    public IndexBuilder IsSparse(bool sparse = true)
    {
        _model.IsSparse = sparse;
        return this;
    }

    public IndexBuilder ExpireAfter(int seconds)
    {
        _model.ExpireAfterSeconds = seconds;
        return this;
    }

    public IndexBuilder HasPartialFilter(BsonDocument filter)
    {
        _model.PartialFilterExpression = filter;
        return this;
    }

    public IndexBuilder HasCollation(string locale, int strength = 3)
    {
        _model.Collation = new CollationDocument { Locale = locale, Strength = strength };
        return this;
    }

    public IndexBuilder IsHidden(bool hidden = true)
    {
        _model.IsHidden = hidden;
        return this;
    }

    public IndexBuilder HasWildcardProjection(BsonDocument projection)
    {
        _model.WildcardProjection = projection;
        return this;
    }
}
