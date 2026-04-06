namespace Bdaya.Abp.MongoDBMigrator.Tests.Migrations;

using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using MongoDB.Driver;
using Volo.Abp.DependencyInjection;

public class Context1_V0_Initial
    : MongoDbMigrationBase<ITestMongoDbContext1>,
        IScopedDependency
{
    public override int Version => 0;

    public override Task Rollback(ITestMongoDbContext1 context, IClientSessionHandle session)
    {
        throw new NotImplementedException();
    }
}
