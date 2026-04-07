namespace Bdaya.Abp.MongoDBMigrator.Schema;

public class MongoDbSchemaModel
{
    public List<MongoCollectionModel> Collections { get; set; } = [];

    public MongoCollectionModel? FindCollection(string name)
        => Collections.Find(c => c.Name == name);
}
