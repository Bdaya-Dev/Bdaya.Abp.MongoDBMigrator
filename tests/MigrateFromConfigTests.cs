using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class MigrateFromConfigTests : MongoDbTestBase
{
    private readonly IMongoDbContextProvider<ITestMongoDbContext1> _context1Provider;
    private readonly IMongoDbContextProvider<ITestMongoDbContext2> _context2Provider;

    public MigrateFromConfigTests()
    {
        _context1Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext1>
        >();
        _context2Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext2>
        >();
    }

    private DefaultMongoDbMigrator CreateMigrator(
        MigratorBehavior behavior,
        int? version = null,
        List<string>? contextIds = null)
    {
        var logger = ServiceProvider.GetRequiredService<ILogger<DefaultMongoDbMigrator>>();
        var migrations = ServiceProvider.GetServices<IMongoDbMigration>();
        var options = Options.Create(new MongoDbMigratorOptions
        {
            Behavior = behavior,
            Version = version,
            ContextIds = contextIds ?? [],
        });
        return new DefaultMongoDbMigrator(logger, migrations, options);
    }

    [Fact]
    public async Task MigrateFromConfig_UpBehavior_UpgradesAllContexts()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();
            var context2 = await _context2Provider.GetDbContextAsync();
            var migrator = CreateMigrator(MigratorBehavior.Up);

            await migrator.MigrateFromConfig(new IMigratableMongoDbContext[] { context1, context2 });

            var history1 = await context1.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context1.ContextId).ToListAsync();
            var history2 = await context2.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context2.ContextId).ToListAsync();

            history1.Count.ShouldBe(3); // V0, V1, V2
            history2.Count.ShouldBe(2); // V0, V1
        });
    }

    [Fact]
    public async Task MigrateFromConfig_VersionBehavior_GoesToExactVersion()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();
            var migrator = CreateMigrator(MigratorBehavior.Version, version: 1);

            await migrator.MigrateFromConfig(context1);

            var history = await context1.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context1.ContextId).ToListAsync();
            history.Count.ShouldBe(2); // V0, V1
            history.Max(x => x.Version).ShouldBe(1);
        });
    }

    [Fact]
    public async Task MigrateFromConfig_VersionBehavior_WithoutVersionSet_Throws()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();
            var migrator = CreateMigrator(MigratorBehavior.Version, version: null);

            await Assert.ThrowsAsync<ArgumentException>(
                () => migrator.MigrateFromConfig(context1));
        });
    }

    [Fact]
    public async Task MigrateFromConfig_DownBehavior_DowngradesOneVersion()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();

            // First upgrade to latest
            var upMigrator = CreateMigrator(MigratorBehavior.Up);
            await upMigrator.MigrateFromConfig(context1);

            // Then downgrade one
            var downMigrator = CreateMigrator(MigratorBehavior.Down);
            await downMigrator.MigrateFromConfig(context1);

            var history = await context1.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context1.ContextId).ToListAsync();
            history.Count.ShouldBe(2); // V0, V1 (V2 removed)
        });
    }

    [Fact]
    public async Task MigrateFromConfig_WithContextIdFilter_OnlyMigratesMatchingContexts()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();
            var context2 = await _context2Provider.GetDbContextAsync();

            // Only allow TestContext1
            var migrator = CreateMigrator(
                MigratorBehavior.Up,
                contextIds: new List<string> { "TestContext1" });

            await migrator.MigrateFromConfig(new IMigratableMongoDbContext[] { context1, context2 });

            var history1 = await context1.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context1.ContextId).ToListAsync();
            var history2 = await context2.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context2.ContextId).ToListAsync();

            history1.Count.ShouldBe(3); // Migrated
            history2.Count.ShouldBe(0); // Skipped
        });
    }

    [Fact]
    public async Task MigrateFromConfig_WithEmptyContextIds_MigratesAll()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context1 = await _context1Provider.GetDbContextAsync();
            var context2 = await _context2Provider.GetDbContextAsync();

            var migrator = CreateMigrator(MigratorBehavior.Up, contextIds: new List<string>());

            await migrator.MigrateFromConfig(new IMigratableMongoDbContext[] { context1, context2 });

            var history1 = await context1.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context1.ContextId).ToListAsync();
            var history2 = await context2.MigrationHistory
                .AsQueryable().Where(x => x.ContextId == context2.ContextId).ToListAsync();

            history1.Count.ShouldBe(3);
            history2.Count.ShouldBe(2);
        });
    }
}
