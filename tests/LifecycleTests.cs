using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class LifecycleTests : MongoDbTestBase
{
    private readonly IMongoDbContextProvider<ITestMongoDbContext2> _context2Provider;
    private readonly IMongoDbMigrator _migrator;

    public LifecycleTests()
    {
        _migrator = ServiceProvider.GetRequiredService<IMongoDbMigrator>();
        _context2Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext2>
        >();
    }

    private static IMongoCollection<BsonDocument> TrackerCollection(ITestMongoDbContext2 context) =>
        context.Database.GetCollection<BsonDocument>("_LifecycleTracker");

    [Fact]
    public async Task Upgrade_CallsBeforeExecuteAndExecute()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context2Provider.GetDbContextAsync();

            // Upgrade to V1 (V0=Initial, V1=LifecycleTracker)
            await _migrator.UpgradeDatabase(context);

            var tracker = await TrackerCollection(context).AsQueryable().ToListAsync();
            var methods = tracker.Select(x => x["method"].AsString).ToList();

            methods.ShouldContain("BeforeExecute");
            methods.ShouldContain("Execute");
            methods.ShouldNotContain("Rollback");
            methods.ShouldNotContain("RollbackBeforeExecute");
        });
    }

    [Fact]
    public async Task Downgrade_CallsRollbackAndRollbackBeforeExecute()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context2Provider.GetDbContextAsync();

            // First upgrade to V1
            await _migrator.UpgradeDatabase(context);

            // Clear tracker so we only see downgrade calls
            await TrackerCollection(context).DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);

            // Downgrade from V1 to V0
            await _migrator.DowngradeDatabase(context);

            var tracker = await TrackerCollection(context).AsQueryable().ToListAsync();
            var methods = tracker.Select(x => x["method"].AsString).ToList();

            methods.ShouldContain("Rollback");
            methods.ShouldContain("RollbackBeforeExecute");
            methods.ShouldNotContain("BeforeExecute");
            methods.ShouldNotContain("Execute");
        });
    }

    [Fact]
    public async Task Upgrade_LifecycleOrder_BeforeExecuteRunsFirst()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context2Provider.GetDbContextAsync();
            await _migrator.UpgradeDatabase(context);

            // Get V1 tracker entries in insertion order
            var tracker = await TrackerCollection(context)
                .Find(new BsonDocument("version", 1))
                .ToListAsync();
            var methods = tracker.Select(x => x["method"].AsString).ToList();

            // BeforeExecute should come before Execute
            var beforeIdx = methods.IndexOf("BeforeExecute");
            var executeIdx = methods.IndexOf("Execute");
            beforeIdx.ShouldBeLessThan(executeIdx);
        });
    }

    [Fact]
    public async Task Downgrade_LifecycleOrder_RollbackBeforeExecuteRunsFirst()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context2Provider.GetDbContextAsync();
            await _migrator.UpgradeDatabase(context);
            await TrackerCollection(context).DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
            await _migrator.DowngradeDatabase(context);

            var tracker = await TrackerCollection(context)
                .Find(new BsonDocument("version", 1))
                .ToListAsync();
            var methods = tracker.Select(x => x["method"].AsString).ToList();

            // RollbackBeforeExecute (non-transactional DDL) runs before Rollback (transactional data)
            var rollbackBeforeIdx = methods.IndexOf("RollbackBeforeExecute");
            var rollbackIdx = methods.IndexOf("Rollback");
            rollbackBeforeIdx.ShouldBeLessThan(rollbackIdx);
        });
    }
}
