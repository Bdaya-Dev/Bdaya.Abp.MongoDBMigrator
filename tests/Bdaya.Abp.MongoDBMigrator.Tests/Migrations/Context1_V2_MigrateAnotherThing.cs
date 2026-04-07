namespace Bdaya.Abp.MongoDBMigrator.Tests.Migrations;

using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using MongoDB.Driver;
using Volo.Abp.DependencyInjection;

public class Context1_V2_MigrateAnotherThing
    : MongoDbMigrationBase<ITestMongoDbContext1>,
        IScopedDependency
{
    public override int Version { get; } = 2;
}
