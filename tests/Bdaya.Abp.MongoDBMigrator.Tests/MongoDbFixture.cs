using Testcontainers.MongoDb;
using Xunit;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

public class MongoDbFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _mongoDbContainer = new MongoDbBuilder()
        .WithImage("mongo:8.0")
        .WithReplicaSet()
        .Build();

    public string ConnectionString => _mongoDbContainer.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _mongoDbContainer.StartAsync();
        // Set connection string before ABP module initialization
        MongoDbMigratorTestModule.TestConnectionString = ConnectionString;
    }

    public async Task DisposeAsync()
    {
        await _mongoDbContainer.DisposeAsync();
    }
}
