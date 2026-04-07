namespace Bdaya.Abp.MongoDBMigrator.Schema;

using MongoDB.Bson;

public class MongoCollectionModel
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
    public ValidationLevel ValidationLevel { get; set; } = ValidationLevel.Off;
    public ValidationAction ValidationAction { get; set; } = ValidationAction.Error;
    public List<MongoIndexModel> Indexes { get; set; } = [];
}

public class TimeSeriesOptions
{
    public required string TimeField { get; set; }
    public string? MetaField { get; set; }
    public TimeSeriesGranularity Granularity { get; set; } = TimeSeriesGranularity.Seconds;
    public int? BucketMaxSpanSeconds { get; set; }
    public int? BucketRoundingSeconds { get; set; }
}

public enum TimeSeriesGranularity
{
    Seconds,
    Minutes,
    Hours
}

public class CollationDocument
{
    public required string Locale { get; set; }
    public int Strength { get; set; } = 3;
    public bool CaseLevel { get; set; }
    public string? CaseFirst { get; set; }
    public bool NumericOrdering { get; set; }
    public string? Alternate { get; set; }
    public string? MaxVariable { get; set; }
    public bool Backwards { get; set; }
}

public class ClusteredIndexOptions
{
    public BsonDocument Key { get; set; } = new BsonDocument("_id", 1);
    public bool Unique { get; set; } = true;
    public string? Name { get; set; }
}

public enum ValidationLevel
{
    Off,
    Strict,
    Moderate
}

public enum ValidationAction
{
    Error,
    Warn
}
