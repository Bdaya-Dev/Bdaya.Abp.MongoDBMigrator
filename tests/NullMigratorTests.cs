using Shouldly;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

public class NullMigratorTests
{
    [Fact]
    public async Task NullMigrator_AllMethods_AreNoOps()
    {
        var migrator = new NullMongoDbMigrator();

        // All methods should complete without error, passing null contexts
        await migrator.UpgradeDatabase(null!);
        await migrator.DowngradeDatabase(null!);
        await migrator.UpdateDatabaseToVersion(null!, 0);
        await migrator.MigrateFromConfig((IMigratableMongoDbContext)null!);
        await migrator.MigrateFromConfig(Array.Empty<IMigratableMongoDbContext>());

        var pending = await migrator.GetPendingMigrations(null!);
        pending.ShouldNotBeNull();
        pending.Count.ShouldBe(0);
    }
}
