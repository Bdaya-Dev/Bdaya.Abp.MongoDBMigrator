namespace Bdaya.Abp.MongoDBMigrator.Design;

public interface IMongoMigrationIdGenerator
{
    string GenerateId(string name);
}

public class MongoMigrationIdGenerator : IMongoMigrationIdGenerator
{
    public string GenerateId(string name)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        return $"{timestamp}_{name}";
    }
}
