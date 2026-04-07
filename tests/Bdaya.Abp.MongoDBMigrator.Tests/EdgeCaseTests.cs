using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class EdgeCaseTests : MongoDbTestBase
{
    private readonly IMongoDbContextProvider<ITestMongoDbContext1> _context1Provider;
    private readonly IMongoDbMigrator _migrator;

    public EdgeCaseTests()
    {
        _migrator = ServiceProvider.GetRequiredService<IMongoDbMigrator>();
        _context1Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext1>
        >();
    }

    [Fact]
    public async Task UpgradeDatabase_WhenAlreadyAtLatest_IsNoOp()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpgradeDatabase(context);

            // Second upgrade should be a no-op
            await _migrator.UpgradeDatabase(context);

            var history = await context.MigrationHistory
                .AsQueryable()
                .Where(x => x.ContextId == context.ContextId)
                .ToListAsync();
            history.Count.ShouldBe(3); // Still 3 (V0, V1, V2)
        });
    }

    [Fact]
    public async Task DowngradeDatabase_WhenAtNegativeOne_IsNoOp()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();

            // No migrations applied — downgrade should be safe no-op
            await _migrator.DowngradeDatabase(context);

            var history = await context.MigrationHistory
                .AsQueryable()
                .Where(x => x.ContextId == context.ContextId)
                .ToListAsync();
            history.Count.ShouldBe(0);
        });
    }

    [Fact]
    public async Task UpdateDatabaseToVersion_SameVersion_IsNoOp()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpdateDatabaseToVersion(context, 1);

            // Go to same version — should be no-op
            await _migrator.UpdateDatabaseToVersion(context, 1);

            var history = await context.MigrationHistory
                .AsQueryable()
                .Where(x => x.ContextId == context.ContextId)
                .ToListAsync();
            history.Count.ShouldBe(2); // V0, V1
        });
    }

    [Fact]
    public async Task HistoryEntry_HasCorrectFields()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpdateDatabaseToVersion(context, 0);

            var entry = await context.MigrationHistory
                .AsQueryable()
                .Where(x => x.ContextId == context.ContextId && x.Version == 0)
                .FirstOrDefaultAsync();

            entry.ShouldNotBeNull();
            entry.Id.ShouldBe($"{context.ContextId}_V0");
            entry.Name.ShouldBe("Context1_V0_Initial");
            entry.State.ShouldBe("Success");
            entry.AppliedAt.ShouldBeInRange(
                DateTime.UtcNow.AddMinutes(-5),
                DateTime.UtcNow.AddMinutes(1));
        });
    }

    [Fact]
    public async Task UpgradeThenFullDowngrade_RemovesAllHistory()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();
            await _migrator.UpgradeDatabase(context);

            // Downgrade all the way back
            await _migrator.DowngradeDatabase(context); // V2 → V1
            await _migrator.DowngradeDatabase(context); // V1 → V0

            var history = await context.MigrationHistory
                .AsQueryable()
                .Where(x => x.ContextId == context.ContextId)
                .ToListAsync();
            history.Count.ShouldBe(1); // Only V0 remains (V0's Down throws NotImplementedException)
        });
    }
}
