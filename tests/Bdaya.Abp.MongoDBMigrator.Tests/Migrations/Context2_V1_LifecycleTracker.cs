using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp.DependencyInjection;

namespace Bdaya.Abp.MongoDBMigrator.Tests.Migrations;

/// <summary>
/// A migration that records all lifecycle method calls by inserting marker documents,
/// allowing tests to verify execution order and which methods were called.
/// </summary>
public class Context2_V1_LifecycleTracker
    : MongoDbMigrationBase<ITestMongoDbContext2>,
        IScopedDependency
{
    public override int Version => 1;

    /// <summary>
    /// We use a separate collection to track which lifecycle methods were called.
    /// </summary>
    private static IMongoCollection<BsonDocument> TrackerCollection(ITestMongoDbContext2 context) =>
        context.Database.GetCollection<BsonDocument>("_LifecycleTracker");

    public override async Task BeforeExecute(
        ITestMongoDbContext2 context,
        IClientSessionHandle session)
    {
        await TrackerCollection(context).InsertOneAsync(
            new BsonDocument { ["method"] = "BeforeExecute", ["version"] = 1 });
    }

    public override async Task Execute(
        ITestMongoDbContext2 context,
        IClientSessionHandle session)
    {
        await TrackerCollection(context).InsertOneAsync(
            new BsonDocument { ["method"] = "Execute", ["version"] = 1 });
    }

    public override async Task Rollback(
        ITestMongoDbContext2 context,
        IClientSessionHandle session)
    {
        await TrackerCollection(context).InsertOneAsync(
            new BsonDocument { ["method"] = "Rollback", ["version"] = 1 });
    }

    public override async Task RollbackBeforeExecute(
        ITestMongoDbContext2 context,
        IClientSessionHandle session)
    {
        await TrackerCollection(context).InsertOneAsync(
            new BsonDocument { ["method"] = "RollbackBeforeExecute", ["version"] = 1 });
    }
}
