namespace Bdaya.Abp.MongoDBMigrator.Schema;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class MongoMigrationAttribute(string migrationId) : Attribute
{
    public string MigrationId { get; } = migrationId;
}
