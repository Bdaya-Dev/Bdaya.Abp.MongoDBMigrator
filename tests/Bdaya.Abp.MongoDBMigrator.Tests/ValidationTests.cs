using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Volo.Abp.MongoDB;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[Collection(MongoTestCollection.Name)]
public class ValidationTests : MongoDbTestBase
{
    private readonly IMongoDbContextProvider<ITestMongoDbContext1> _context1Provider;

    public ValidationTests()
    {
        _context1Provider = ServiceProvider.GetRequiredService<
            IMongoDbContextProvider<ITestMongoDbContext1>
        >();
    }

    private DefaultMongoDbMigrator CreateMigratorWith(params IMongoDbMigration[] migrations)
    {
        var logger = ServiceProvider.GetRequiredService<ILogger<DefaultMongoDbMigrator>>();
        var options = Options.Create(new MongoDbMigratorOptions { Behavior = MigratorBehavior.Up });
        return new DefaultMongoDbMigrator(logger, migrations, options);
    }

    [Fact]
    public async Task UpgradeDatabase_WithDuplicateVersions_Throws()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();

            var dup1 = new FakeMigration(typeof(ITestMongoDbContext1), 0, "First");
            var dup2 = new FakeMigration(typeof(ITestMongoDbContext1), 0, "Duplicate");
            var migrator = CreateMigratorWith(dup1, dup2);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => migrator.UpgradeDatabase(context));
            ex.Message.ShouldContain("Duplicate migration versions");
            ex.Message.ShouldContain("0");
        });
    }

    [Fact]
    public async Task UpgradeDatabase_WithVersionGap_Throws()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();

            var v0 = new FakeMigration(typeof(ITestMongoDbContext1), 0, "V0");
            // Gap: skip version 1
            var v2 = new FakeMigration(typeof(ITestMongoDbContext1), 2, "V2");
            var migrator = CreateMigratorWith(v0, v2);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => migrator.UpgradeDatabase(context));
            ex.Message.ShouldContain("gap");
        });
    }

    [Fact]
    public async Task GetPendingMigrations_WithDuplicateVersions_Throws()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await _context1Provider.GetDbContextAsync();

            var dup1 = new FakeMigration(typeof(ITestMongoDbContext1), 0, "First");
            var dup2 = new FakeMigration(typeof(ITestMongoDbContext1), 0, "Duplicate");
            var migrator = CreateMigratorWith(dup1, dup2);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => migrator.GetPendingMigrations(context));
        });
    }

    /// <summary>
    /// Minimal fake migration for testing validation logic without needing real DB operations.
    /// </summary>
    private class FakeMigration : IMongoDbMigration
    {
        public FakeMigration(Type contextType, int version, string name)
        {
            ContextType = contextType;
            Version = version;
            Name = name;
        }

        public int Version { get; }
        public string Name { get; }
        public Type ContextType { get; }

        public Task BeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session) => Task.CompletedTask;
        public Task Execute(IMigratableMongoDbContext context, IClientSessionHandle session) => Task.CompletedTask;
        public Task Rollback(IMigratableMongoDbContext context, IClientSessionHandle session) => Task.CompletedTask;
        public Task RollbackBeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session) => Task.CompletedTask;
    }
}
