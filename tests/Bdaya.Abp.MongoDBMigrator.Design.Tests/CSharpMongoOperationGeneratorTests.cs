namespace Bdaya.Abp.MongoDBMigrator.Design.Tests;

using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;
using Shouldly;
using Xunit;

public class CSharpMongoOperationGeneratorTests
{
    private readonly CSharpMongoOperationGenerator _generator = new();

    private string Generate(params MongoMigrationOperation[] operations)
    {
        var sb = new IndentedStringBuilder();
        _generator.Generate("mb", operations, sb);
        return sb.ToString();
    }

    [Fact]
    public void CreateCollection_BasicName()
    {
        var code = Generate(new CreateCollectionOperation { Name = "users" });
        code.ShouldContain("mb.CreateCollection(");
        code.ShouldContain("name: \"users\"");
    }

    [Fact]
    public void CreateCollection_WithCapped()
    {
        var code = Generate(new CreateCollectionOperation
        {
            Name = "logs",
            IsCapped = true,
            CappedSize = 1048576,
            CappedMax = 5000
        });
        code.ShouldContain("capped: true");
        code.ShouldContain("cappedSize: 1048576L");
        code.ShouldContain("cappedMax: 5000L");
    }

    [Fact]
    public void CreateCollection_WithTimeSeries()
    {
        var code = Generate(new CreateCollectionOperation
        {
            Name = "metrics",
            TimeSeries = new TimeSeriesOptions
            {
                TimeField = "timestamp",
                MetaField = "source",
                Granularity = TimeSeriesGranularity.Minutes
            }
        });
        code.ShouldContain("TimeField = \"timestamp\"");
        code.ShouldContain("MetaField = \"source\"");
        code.ShouldContain("TimeSeriesGranularity.Minutes");
    }

    [Fact]
    public void DropCollection_GeneratesCorrectly()
    {
        var code = Generate(new DropCollectionOperation { Name = "legacy" });
        code.ShouldContain("mb.DropCollection(\"legacy\")");
    }

    [Fact]
    public void RenameCollection_GeneratesCorrectly()
    {
        var code = Generate(new RenameCollectionOperation { OldName = "old", NewName = "new" });
        code.ShouldContain("mb.RenameCollection(\"old\", \"new\")");
    }

    [Fact]
    public void CreateIndex_Basic()
    {
        var code = Generate(new CreateIndexOperation
        {
            CollectionName = "users",
            IndexName = "IX_email",
            KeySpec = new BsonDocument("email", 1),
            IsUnique = true
        });
        code.ShouldContain("mb.CreateIndex(");
        code.ShouldContain("collection: \"users\"");
        code.ShouldContain("name: \"IX_email\"");
        code.ShouldContain("unique: true");
    }

    [Fact]
    public void CreateIndex_WithTtlAndSparse()
    {
        var code = Generate(new CreateIndexOperation
        {
            CollectionName = "sessions",
            IndexName = "IX_ttl",
            KeySpec = new BsonDocument("createdAt", 1),
            IsSparse = true,
            ExpireAfterSeconds = 3600
        });
        code.ShouldContain("sparse: true");
        code.ShouldContain("expireAfterSeconds: 3600");
    }

    [Fact]
    public void DropIndex_GeneratesCorrectly()
    {
        var code = Generate(new DropIndexOperation
        {
            CollectionName = "users",
            IndexName = "IX_old"
        });
        code.ShouldContain("mb.DropIndex(\"users\", \"IX_old\")");
    }

    [Fact]
    public void AlterIndex_Hidden()
    {
        var code = Generate(new AlterIndexOperation
        {
            CollectionName = "users",
            IndexName = "IX_email",
            Hidden = true
        });
        code.ShouldContain("mb.AlterIndex(");
        code.ShouldContain("hidden: true");
    }

    [Fact]
    public void AlterIndex_Ttl()
    {
        var code = Generate(new AlterIndexOperation
        {
            CollectionName = "sessions",
            IndexName = "IX_ttl",
            ExpireAfterSeconds = 7200
        });
        code.ShouldContain("expireAfterSeconds: 7200");
    }

    [Fact]
    public void AlterValidator_WithSchema()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"" }");
        var code = Generate(new AlterCollectionValidatorOperation
        {
            CollectionName = "users",
            NewValidator = schema,
            NewValidationLevel = ValidationLevel.Strict
        });
        code.ShouldContain("mb.AlterCollectionValidator(");
        code.ShouldContain("collection: \"users\"");
        code.ShouldContain("ValidationLevel.Strict");
    }

    [Fact]
    public void AlterValidator_RemoveValidator()
    {
        var code = Generate(new AlterCollectionValidatorOperation
        {
            CollectionName = "users",
            NewValidator = null
        });
        code.ShouldContain("validator: null");
    }

    [Fact]
    public void AlterChangeStream_Enable()
    {
        var code = Generate(new AlterCollectionChangeStreamOperation
        {
            CollectionName = "orders",
            Enabled = true
        });
        code.ShouldContain("mb.AlterCollectionChangeStream(\"orders\", enabled: true)");
    }

    [Fact]
    public void AlterTtl_GeneratesCorrectly()
    {
        var code = Generate(new AlterCollectionTtlOperation
        {
            CollectionName = "sessions",
            ExpireAfterSeconds = 7200
        });
        code.ShouldContain("mb.AlterCollectionTtl(\"sessions\", expireAfterSeconds: 7200)");
    }

    [Fact]
    public void RunCommand_GeneratesCorrectly()
    {
        var cmd = BsonDocument.Parse(@"{ ""compact"": ""users"" }");
        var code = Generate(new RunCommandOperation { Command = cmd });
        code.ShouldContain("mb.RunCommand(BsonDocument.Parse(");
    }

    [Fact]
    public void MultipleOperations_GeneratesAll()
    {
        var code = Generate(
            new CreateCollectionOperation { Name = "a" },
            new CreateCollectionOperation { Name = "b" },
            new DropCollectionOperation { Name = "c" }
        );
        code.ShouldContain("\"a\"");
        code.ShouldContain("\"b\"");
        code.ShouldContain("\"c\"");
    }
}
