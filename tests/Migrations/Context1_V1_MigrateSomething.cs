namespace Bdaya.Abp.MongoDBMigrator.Tests.Migrations;

using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;
using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp.DependencyInjection;

public class Context1_V1_MigrateSomething
    : MongoDbMigrationBase<ITestMongoDbContext1>,
        IScopedDependency
{
    public override int Version => 1;

    static IMongoCollection<BsonDocument> Entity1Collection(ITestMongoDbContext1 context) =>
        context.Database.GetCollection<BsonDocument>(
            context.Entity1.CollectionNamespace.CollectionName
        );

    private readonly Guid _specificId = Guid.Parse("1f185584-91ed-4ff5-8c7c-0744101c5cf6");

    public override async Task Rollback(
        ITestMongoDbContext1 context,
        IClientSessionHandle session
    )
    {
        await Entity1Collection(context)
            .DeleteOneAsync(
                new BsonDocument()
                {
                    ["_id"] = new BsonBinaryData(_specificId, GuidRepresentation.Standard)
                }
            );
    }

    public override async Task Execute(
        ITestMongoDbContext1 context,
        IClientSessionHandle session
    )
    {
        await Entity1Collection(context)
            .InsertOneAsync(
                new BsonDocument()
                {
                    ["_id"] = new BsonBinaryData(_specificId, GuidRepresentation.Standard),
                    ["IntProperty"] = 15,
                    ["StringProperty"] = "Hello"
                }
            );
    }
}
