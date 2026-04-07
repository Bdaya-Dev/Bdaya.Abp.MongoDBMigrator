namespace Bdaya.Abp.MongoDBMigrator.Design.Tests;

using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;
using Shouldly;
using Xunit;

public class MongoModelBuilderTests
{
    [Fact]
    public void Build_EmptyModel_ReturnsEmptyCollections()
    {
        var builder = new MongoModelBuilder();
        var model = builder.Build();
        model.Collections.ShouldBeEmpty();
    }

    [Fact]
    public void Collection_CreatesCollectionWithName()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users");
        var model = builder.Build();

        model.Collections.Count.ShouldBe(1);
        model.Collections[0].Name.ShouldBe("users");
    }

    [Fact]
    public void Collection_WithConfigure_SetsProperties()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("logs", c =>
        {
            c.IsCapped(1024 * 1024, max: 5000);
        });
        var model = builder.Build();

        var coll = model.Collections[0];
        coll.IsCapped.ShouldBeTrue();
        coll.CappedSize.ShouldBe(1024 * 1024);
        coll.CappedMax.ShouldBe(5000);
    }

    [Fact]
    public void Collection_WithTimeSeries_SetsTimeSeriesOptions()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("metrics", c =>
        {
            c.HasTimeSeries("timestamp", metaField: "source", granularity: TimeSeriesGranularity.Minutes);
        });
        var model = builder.Build();

        var ts = model.Collections[0].TimeSeries;
        ts.ShouldNotBeNull();
        ts.TimeField.ShouldBe("timestamp");
        ts.MetaField.ShouldBe("source");
        ts.Granularity.ShouldBe(TimeSeriesGranularity.Minutes);
    }

    [Fact]
    public void Collection_WithCollation_SetsCollationOptions()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("items", c =>
        {
            c.HasCollation("en", strength: 2);
        });
        var model = builder.Build();

        var coll = model.Collections[0].Collation;
        coll.ShouldNotBeNull();
        coll.Locale.ShouldBe("en");
        coll.Strength.ShouldBe(2);
    }

    [Fact]
    public void Collection_WithValidator_SetsValidatorAndLevel()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"", ""required"": [""name""] }");
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasValidator(schema, ValidationLevel.Moderate, ValidationAction.Warn);
        });
        var model = builder.Build();

        var coll = model.Collections[0];
        coll.Validator.ShouldBe(schema);
        coll.ValidationLevel.ShouldBe(ValidationLevel.Moderate);
        coll.ValidationAction.ShouldBe(ValidationAction.Warn);
    }

    [Fact]
    public void Collection_WithChangeStreamImages_SetsFlag()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("orders", c =>
        {
            c.HasChangeStreamPreAndPostImages();
        });
        var model = builder.Build();

        model.Collections[0].ChangeStreamPreAndPostImages.ShouldBeTrue();
    }

    [Fact]
    public void Collection_WithClusteredIndex_SetsOptions()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("events", c =>
        {
            c.HasClusteredIndex("events_clustered");
        });
        var model = builder.Build();

        var ci = model.Collections[0].ClusteredIndex;
        ci.ShouldNotBeNull();
        ci.Name.ShouldBe("events_clustered");
        ci.Unique.ShouldBeTrue();
    }

    [Fact]
    public void HasIndex_CreatesIndex()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_users_email", i => i
                .Key("email")
                .IsUnique()
            );
        });
        var model = builder.Build();

        var idx = model.Collections[0].Indexes[0];
        idx.Name.ShouldBe("IX_users_email");
        idx.KeySpec["email"].ShouldBe(BsonValue.Create(1));
        idx.IsUnique.ShouldBeTrue();
    }

    [Fact]
    public void HasIndex_CompoundKey()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_users_name_email", i => i
                .Key("name")
                .Key("email", IndexDirection.Descending)
            );
        });
        var model = builder.Build();

        var idx = model.Collections[0].Indexes[0];
        idx.KeySpec["name"].ShouldBe(BsonValue.Create(1));
        idx.KeySpec["email"].ShouldBe(BsonValue.Create(-1));
    }

    [Fact]
    public void HasIndex_WithTtlAndSparse()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("sessions", c =>
        {
            c.HasIndex("IX_sessions_createdAt", i => i
                .Key("createdAt")
                .ExpireAfter(3600)
                .IsSparse()
            );
        });
        var model = builder.Build();

        var idx = model.Collections[0].Indexes[0];
        idx.ExpireAfterSeconds.ShouldBe(3600);
        idx.IsSparse.ShouldBeTrue();
    }

    [Fact]
    public void HasIndex_WithPartialFilter()
    {
        var filter = BsonDocument.Parse(@"{ ""status"": ""active"" }");
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_users_active", i => i
                .Key("email")
                .HasPartialFilter(filter)
            );
        });
        var model = builder.Build();

        model.Collections[0].Indexes[0].PartialFilterExpression.ShouldBe(filter);
    }

    [Fact]
    public void HasIndex_TextIndex()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("articles", c =>
        {
            c.HasIndex("IX_articles_text", i => i
                .Key("title", IndexDirection.Text)
                .Key("body", IndexDirection.Text)
            );
        });
        var model = builder.Build();

        var idx = model.Collections[0].Indexes[0];
        idx.KeySpec["title"].ShouldBe(BsonValue.Create("text"));
        idx.KeySpec["body"].ShouldBe(BsonValue.Create("text"));
    }

    [Fact]
    public void HasIndex_HashedIndex()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_users_shardKey", i => i
                .Key("tenantId", IndexDirection.Hashed)
            );
        });
        var model = builder.Build();

        model.Collections[0].Indexes[0].KeySpec["tenantId"].ShouldBe(BsonValue.Create("hashed"));
    }

    [Fact]
    public void HasIndex_Hidden()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_users_old", i => i
                .Key("oldField")
                .IsHidden()
            );
        });
        var model = builder.Build();

        model.Collections[0].Indexes[0].IsHidden.ShouldBeTrue();
    }

    [Fact]
    public void MultipleCollections()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users");
        builder.Collection("orders");
        builder.Collection("products");
        var model = builder.Build();

        model.Collections.Count.ShouldBe(3);
        model.Collections.Select(c => c.Name).ShouldBe(new[] { "users", "orders", "products" });
    }

    [Fact]
    public void FindCollection_Exists()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users");
        builder.Collection("orders");
        var model = builder.Build();

        model.FindCollection("orders").ShouldNotBeNull();
        model.FindCollection("orders")!.Name.ShouldBe("orders");
    }

    [Fact]
    public void FindCollection_NotExists()
    {
        var builder = new MongoModelBuilder();
        builder.Collection("users");
        var model = builder.Build();

        model.FindCollection("missing").ShouldBeNull();
    }
}
