using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class CreationTests : MongoDbTestBase
{
    [Fact]
    public void AllServicesAreRegistered()
    {
        _ = ServiceProvider.GetRequiredService<IMongoDbContextProvider<ITestMongoDbContext1>>();
        var _context1 = ServiceProvider.GetRequiredService<ITestMongoDbContext1>();
        var _context2 = ServiceProvider.GetRequiredService<ITestMongoDbContext2>();
        var migrator = ServiceProvider.GetRequiredService<IMongoDbMigrator>();

        Assert.IsType<TestMongoDbContext1>(_context1);
        Assert.IsType<TestMongoDbContext2>(_context2);
        Assert.IsType<DefaultMongoDbMigrator>(migrator);

        var c1Migrations = ServiceProvider
            .GetServices<IMongoDbMigration>()
            .OfType<IMongoDbMigration<ITestMongoDbContext1>>()
            .ToList();
        var c2Migrations = ServiceProvider
            .GetServices<IMongoDbMigration>()
            .OfType<IMongoDbMigration<ITestMongoDbContext2>>()
            .ToList();

        c1Migrations.Count.ShouldBe(3);
        c2Migrations.Count.ShouldBe(2);

        var allMigrations = ServiceProvider.GetServices<IMongoDbMigration>().ToList();
        allMigrations.Count.ShouldBe(5);
    }
}
