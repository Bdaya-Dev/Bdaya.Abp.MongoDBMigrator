namespace Bdaya.Abp.MongoDBMigrator.Design.Tests;

using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;
using Shouldly;
using Xunit;

public class CSharpMongoSnapshotGeneratorTests
{
    private readonly CSharpMongoSnapshotGenerator _generator = new();

    private static MongoDbSchemaModel BuildModel(Action<MongoModelBuilder> configure)
    {
        var builder = new MongoModelBuilder();
        configure(builder);
        return builder.Build();
    }

    [Fact]
    public void EmptyModel_GeneratesEmptySnapshot()
    {
        var model = BuildModel(_ => { });
        var code = _generator.GenerateSnapshot("MyApp.Migrations", "MyModelSnapshot", model);

        code.ShouldContain("partial class MyModelSnapshot : MongoModelSnapshot");
        code.ShouldContain("namespace MyApp.Migrations;");
        code.ShouldContain("public override void BuildModel(MongoModelBuilder builder)");
    }

    [Fact]
    public void NoNamespace_OmitsNamespace()
    {
        var model = BuildModel(_ => { });
        var code = _generator.GenerateSnapshot(null, "MySnapshot", model);

        code.ShouldNotContain("namespace");
    }

    [Fact]
    public void SimpleCollection_GeneratesBuilderCall()
    {
        var model = BuildModel(b => b.Collection("users"));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("builder.Collection(\"users\"");
    }

    [Fact]
    public void CappedCollection_GeneratesIsCapped()
    {
        var model = BuildModel(b => b.Collection("logs", c => c.IsCapped(1048576, max: 1000)));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("c.IsCapped(1048576L, max: 1000L)");
    }

    [Fact]
    public void TimeSeries_GeneratesHasTimeSeries()
    {
        var model = BuildModel(b => b.Collection("metrics", c =>
            c.HasTimeSeries("ts", metaField: "src", granularity: TimeSeriesGranularity.Hours)));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("c.HasTimeSeries(\"ts\", metaField: \"src\", granularity: TimeSeriesGranularity.Hours)");
    }

    [Fact]
    public void Index_GeneratesFluentChain()
    {
        var model = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique())));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("c.HasIndex(\"IX_email\"");
        code.ShouldContain(".Key(\"email\")");
        code.ShouldContain(".IsUnique()");
    }

    [Fact]
    public void CompoundIndex_GeneratesMultipleKeys()
    {
        var model = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_compound", i => i
                .Key("name")
                .Key("email", IndexDirection.Descending))));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain(".Key(\"name\")");
        code.ShouldContain(".Key(\"email\", IndexDirection.Descending)");
    }

    [Fact]
    public void IndexWithAllOptions_GeneratesAllFluentCalls()
    {
        var filter = BsonDocument.Parse(@"{ ""status"": ""active"" }");
        var model = BuildModel(b => b.Collection("items", c =>
            c.HasIndex("IX_complex", i => i
                .Key("field")
                .IsUnique()
                .IsSparse()
                .ExpireAfter(3600)
                .IsHidden()
                .HasPartialFilter(filter))));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain(".IsUnique()");
        code.ShouldContain(".IsSparse()");
        code.ShouldContain(".ExpireAfter(3600)");
        code.ShouldContain(".IsHidden()");
        code.ShouldContain(".HasPartialFilter(BsonDocument.Parse(");
    }

    [Fact]
    public void Validator_GeneratesHasValidator()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"" }");
        var model = BuildModel(b => b.Collection("users", c =>
            c.HasValidator(schema, ValidationLevel.Moderate, ValidationAction.Warn)));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("c.HasValidator(BsonDocument.Parse(");
        code.ShouldContain("ValidationLevel.Moderate");
        code.ShouldContain("ValidationAction.Warn");
    }

    [Fact]
    public void ChangeStreamImages_GeneratesFlag()
    {
        var model = BuildModel(b => b.Collection("orders", c =>
            c.HasChangeStreamPreAndPostImages()));
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("c.HasChangeStreamPreAndPostImages()");
    }

    [Fact]
    public void MultipleCollections_GeneratesAll()
    {
        var model = BuildModel(b =>
        {
            b.Collection("users");
            b.Collection("orders");
            b.Collection("products");
        });
        var code = _generator.GenerateSnapshot("App", "Snap", model);

        code.ShouldContain("\"users\"");
        code.ShouldContain("\"orders\"");
        code.ShouldContain("\"products\"");
    }
}
