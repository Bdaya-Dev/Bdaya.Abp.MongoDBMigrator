using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class PendingMigrationTests : MongoDbTestBase
{
    private readonly IMongoDbContextProvider<ITestMongoDbContext1> _context1Provider;
    private readonly IMongoDbMigrator _migrator;

    public PendingMigrationTests()
    {
        _migrator = ServiceProvider.GetRequiredService<IMongoDbMigrator>();
        _context1Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext1>
        >();
    }

    [Fact]
    public async Task GetPendingMigrations_WhenNoneApplied_ReturnsAll()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            var pending = await _migrator.GetPendingMigrations(context);
            pending.Count.ShouldBe(3);
            pending[0].Version.ShouldBe(0);
            pending[0].Name.ShouldBe("Context1_V0_Initial");
            pending[0].Direction.ShouldBe(MigrationDirection.Up);
            pending[1].Version.ShouldBe(1);
            pending[2].Version.ShouldBe(2);
        });
    }

    [Fact]
    public async Task GetPendingMigrations_AfterPartialUpgrade_ReturnsRemaining()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpdateDatabaseToVersion(context, 1);

            var pending = await _migrator.GetPendingMigrations(context);
            pending.Count.ShouldBe(1);
            pending[0].Version.ShouldBe(2);
            pending[0].Name.ShouldBe("Context1_V2_MigrateAnotherThing");
        });
    }

    [Fact]
    public async Task GetPendingMigrations_WhenFullyUpgraded_ReturnsEmpty()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpgradeDatabase(context);

            var pending = await _migrator.GetPendingMigrations(context);
            pending.Count.ShouldBe(0);
        });
    }
}
