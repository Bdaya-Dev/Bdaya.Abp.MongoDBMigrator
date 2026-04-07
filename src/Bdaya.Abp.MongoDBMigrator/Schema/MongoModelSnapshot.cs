namespace Bdaya.Abp.MongoDBMigrator.Schema;

/// <summary>
/// Base class for generated model snapshots.
/// Each context gets a snapshot that describes its latest schema.
/// </summary>
public abstract class MongoModelSnapshot
{
    public abstract void BuildModel(MongoModelBuilder builder);

    public MongoDbSchemaModel CreateModel()
    {
        var builder = new MongoModelBuilder();
        BuildModel(builder);
        return builder.Build();
    }
}
