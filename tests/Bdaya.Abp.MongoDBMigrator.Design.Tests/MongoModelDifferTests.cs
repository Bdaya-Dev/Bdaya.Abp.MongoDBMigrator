namespace Bdaya.Abp.MongoDBMigrator.Design.Tests;

using Bdaya.Abp.MongoDBMigrator.Diff;
using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;
using Shouldly;
using Xunit;

public class MongoModelDifferTests
{
    private readonly MongoModelDiffer _differ = new();

    private static MongoDbSchemaModel BuildModel(Action<MongoModelBuilder> configure)
    {
        var builder = new MongoModelBuilder();
        configure(builder);
        return builder.Build();
    }

    [Fact]
    public void NullToNull_NoDifferences()
    {
        _differ.HasDifferences(null, null).ShouldBeFalse();
        _differ.GetDifferences(null, null).ShouldBeEmpty();
    }

    [Fact]
    public void EmptyToEmpty_NoDifferences()
    {
        var source = BuildModel(_ => { });
        var target = BuildModel(_ => { });
        _differ.HasDifferences(source, target).ShouldBeFalse();
    }

    [Fact]
    public void IdenticalModels_NoDifferences()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique())));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique())));

        _differ.HasDifferences(source, target).ShouldBeFalse();
    }

    // ═══ Collection Add/Remove ═══

    [Fact]
    public void NullToModel_CreatesAllCollections()
    {
        var target = BuildModel(b =>
        {
            b.Collection("users");
            b.Collection("orders");
        });

        var ops = _differ.GetDifferences(null, target);
        ops.OfType<CreateCollectionOperation>().Count().ShouldBe(2);
    }

    [Fact]
    public void ModelToNull_DropsAllCollections()
    {
        var source = BuildModel(b =>
        {
            b.Collection("users");
            b.Collection("orders");
        });

        var ops = _differ.GetDifferences(source, null);
        ops.OfType<DropCollectionOperation>().Count().ShouldBe(2);
        ops.OfType<DropCollectionOperation>().ShouldAllBe(o => o.IsDestructiveChange);
    }

    [Fact]
    public void AddCollection_ProducesCreateOperation()
    {
        var source = BuildModel(b => b.Collection("users"));
        var target = BuildModel(b =>
        {
            b.Collection("users");
            b.Collection("orders");
        });

        var ops = _differ.GetDifferences(source, target);
        var create = ops.OfType<CreateCollectionOperation>().Single();
        create.Name.ShouldBe("orders");
    }

    [Fact]
    public void RemoveCollection_ProducesDropOperation()
    {
        var source = BuildModel(b =>
        {
            b.Collection("users");
            b.Collection("legacy");
        });
        var target = BuildModel(b => b.Collection("users"));

        var ops = _differ.GetDifferences(source, target);
        var drop = ops.OfType<DropCollectionOperation>().Single();
        drop.Name.ShouldBe("legacy");
        drop.IsDestructiveChange.ShouldBeTrue();
    }

    [Fact]
    public void AddCappedCollection_ProducesCreateWithOptions()
    {
        var source = BuildModel(_ => { });
        var target = BuildModel(b => b.Collection("logs", c => c.IsCapped(1048576, 1000)));

        var create = _differ.GetDifferences(source, target).OfType<CreateCollectionOperation>().Single();
        create.IsCapped.ShouldBeTrue();
        create.CappedSize.ShouldBe(1048576);
        create.CappedMax.ShouldBe(1000);
    }

    [Fact]
    public void AddTimeSeriesCollection_ProducesCreateWithTimeSeries()
    {
        var source = BuildModel(_ => { });
        var target = BuildModel(b => b.Collection("metrics", c =>
            c.HasTimeSeries("timestamp", "source", TimeSeriesGranularity.Minutes)));

        var create = _differ.GetDifferences(source, target).OfType<CreateCollectionOperation>().Single();
        create.TimeSeries.ShouldNotBeNull();
        create.TimeSeries!.TimeField.ShouldBe("timestamp");
        create.TimeSeries.MetaField.ShouldBe("source");
        create.TimeSeries.Granularity.ShouldBe(TimeSeriesGranularity.Minutes);
    }

    [Fact]
    public void AddCollectionWithIndexes_ProducesCreateAndIndexOps()
    {
        var source = BuildModel(_ => { });
        var target = BuildModel(b => b.Collection("users", c =>
        {
            c.HasIndex("IX_email", i => i.Key("email").IsUnique());
            c.HasIndex("IX_name", i => i.Key("name"));
        }));

        var ops = _differ.GetDifferences(source, target);
        ops.OfType<CreateCollectionOperation>().Count().ShouldBe(1);
        ops.OfType<CreateIndexOperation>().Count().ShouldBe(2);
    }

    // ═══ Validator Changes ═══

    [Fact]
    public void AddValidator_ProducesAlterValidatorOp()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"" }");
        var source = BuildModel(b => b.Collection("users"));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasValidator(schema, ValidationLevel.Strict)));

        var alter = _differ.GetDifferences(source, target).OfType<AlterCollectionValidatorOperation>().Single();
        alter.CollectionName.ShouldBe("users");
        alter.NewValidator.ShouldBe(schema);
        alter.NewValidationLevel.ShouldBe(ValidationLevel.Strict);
    }

    [Fact]
    public void ChangeValidationLevel_ProducesAlterOp()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"" }");
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasValidator(schema, ValidationLevel.Moderate)));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasValidator(schema, ValidationLevel.Strict)));

        var alter = _differ.GetDifferences(source, target).OfType<AlterCollectionValidatorOperation>().Single();
        alter.NewValidationLevel.ShouldBe(ValidationLevel.Strict);
    }

    [Fact]
    public void RemoveValidator_ProducesAlterWithNull()
    {
        var schema = BsonDocument.Parse(@"{ ""bsonType"": ""object"" }");
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasValidator(schema, ValidationLevel.Strict)));
        var target = BuildModel(b => b.Collection("users"));

        var alter = _differ.GetDifferences(source, target).OfType<AlterCollectionValidatorOperation>().Single();
        alter.NewValidator.ShouldBeNull();
    }

    // ═══ ChangeStream Pre/Post Images ═══

    [Fact]
    public void EnableChangeStream_ProducesAlterOp()
    {
        var source = BuildModel(b => b.Collection("orders"));
        var target = BuildModel(b => b.Collection("orders", c =>
            c.HasChangeStreamPreAndPostImages()));

        var alter = _differ.GetDifferences(source, target).OfType<AlterCollectionChangeStreamOperation>().Single();
        alter.CollectionName.ShouldBe("orders");
        alter.Enabled.ShouldBeTrue();
    }

    // ═══ Index Operations ═══

    [Fact]
    public void AddIndex_ProducesCreateIndexOp()
    {
        var source = BuildModel(b => b.Collection("users"));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique())));

        var create = _differ.GetDifferences(source, target).OfType<CreateIndexOperation>().Single();
        create.CollectionName.ShouldBe("users");
        create.IndexName.ShouldBe("IX_email");
        create.KeySpec["email"].ShouldBe(BsonValue.Create(1));
        create.IsUnique.ShouldBeTrue();
    }

    [Fact]
    public void RemoveIndex_ProducesDropIndexOp()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email"))));
        var target = BuildModel(b => b.Collection("users"));

        var drop = _differ.GetDifferences(source, target).OfType<DropIndexOperation>().Single();
        drop.CollectionName.ShouldBe("users");
        drop.IndexName.ShouldBe("IX_email");
    }

    [Fact]
    public void ChangeIndexKey_ProducesDropAndCreate()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_search", i => i.Key("name"))));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_search", i => i.Key("name").Key("email"))));

        var ops = _differ.GetDifferences(source, target);
        ops.OfType<DropIndexOperation>().Single().IndexName.ShouldBe("IX_search");
        ops.OfType<CreateIndexOperation>().Single().IndexName.ShouldBe("IX_search");
    }

    [Fact]
    public void ChangeIndexUniqueness_ProducesDropAndCreate()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email"))));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique())));

        var ops = _differ.GetDifferences(source, target);
        ops.OfType<DropIndexOperation>().Count().ShouldBe(1);
        ops.OfType<CreateIndexOperation>().Single().IsUnique.ShouldBeTrue();
    }

    [Fact]
    public void ChangeIndexTtl_ProducesAlterIndexOp()
    {
        var source = BuildModel(b => b.Collection("sessions", c =>
            c.HasIndex("IX_ttl", i => i.Key("createdAt").ExpireAfter(3600))));
        var target = BuildModel(b => b.Collection("sessions", c =>
            c.HasIndex("IX_ttl", i => i.Key("createdAt").ExpireAfter(7200))));

        var alter = _differ.GetDifferences(source, target).OfType<AlterIndexOperation>().Single();
        alter.IndexName.ShouldBe("IX_ttl");
        alter.ExpireAfterSeconds.ShouldBe(7200);
        alter.Hidden.ShouldBeNull(); // only TTL changed
    }

    [Fact]
    public void ToggleIndexHidden_ProducesAlterIndexOp()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_old", i => i.Key("old"))));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_old", i => i.Key("old").IsHidden())));

        var alter = _differ.GetDifferences(source, target).OfType<AlterIndexOperation>().Single();
        alter.Hidden.ShouldBe(true);
    }

    [Fact]
    public void UnchangedIndex_NoDifferences()
    {
        var source = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique().IsSparse())));
        var target = BuildModel(b => b.Collection("users", c =>
            c.HasIndex("IX_email", i => i.Key("email").IsUnique().IsSparse())));

        _differ.GetDifferences(source, target).ShouldBeEmpty();
    }

    // ═══ Immutable Property Warnings ═══

    [Fact]
    public void ChangeCapped_ProducesWarning()
    {
        var source = BuildModel(b => b.Collection("logs", c => c.IsCapped(1024)));
        var target = BuildModel(b => b.Collection("logs"));

        _differ.GetDifferences(source, target);
        _differ.Warnings.ShouldContain(w => w.Contains("capped"));
    }

    [Fact]
    public void ChangeTimeSeries_ProducesWarning()
    {
        var source = BuildModel(b => b.Collection("metrics", c =>
            c.HasTimeSeries("ts")));
        var target = BuildModel(b => b.Collection("metrics", c =>
            c.HasTimeSeries("timestamp")));

        _differ.GetDifferences(source, target);
        _differ.Warnings.ShouldContain(w => w.Contains("Time series"));
    }

    // ═══ Operation Ordering ═══

    [Fact]
    public void Operations_SortedCorrectly()
    {
        var source = BuildModel(b =>
        {
            b.Collection("legacy");
            b.Collection("users", c =>
                c.HasIndex("IX_old", i => i.Key("old")));
        });
        var target = BuildModel(b =>
        {
            b.Collection("newcoll");
            b.Collection("users", c =>
                c.HasIndex("IX_new", i => i.Key("new")));
        });

        var ops = _differ.GetDifferences(source, target);

        // CreateCollection should come first
        var firstOpType = ops[0].GetType();
        firstOpType.ShouldBe(typeof(CreateCollectionOperation));

        // DropCollection should come last
        var lastOpType = ops[^1].GetType();
        lastOpType.ShouldBe(typeof(DropCollectionOperation));
    }

    // ═══ Complex Scenario ═══

    [Fact]
    public void ComplexDiff_MultipleChanges()
    {
        var source = BuildModel(b =>
        {
            b.Collection("users", c =>
            {
                c.HasIndex("IX_email", i => i.Key("email").IsUnique());
                c.HasIndex("IX_old", i => i.Key("deprecated"));
            });
            b.Collection("legacy_data");
        });

        var target = BuildModel(b =>
        {
            b.Collection("users", c =>
            {
                c.HasIndex("IX_email", i => i.Key("email").IsUnique()); // unchanged
                c.HasIndex("IX_name_tenant", i => i.Key("name").Key("tenantId")); // new
                c.HasValidator(BsonDocument.Parse(@"{ ""bsonType"": ""object"" }"), ValidationLevel.Moderate);
            });
            b.Collection("audit_logs", c =>
            {
                c.HasTimeSeries("timestamp", "source");
            });
        });

        var ops = _differ.GetDifferences(source, target);

        // Should have: CreateCollection(audit_logs), DropIndex(IX_old), 
        // AlterValidator(users), CreateIndex(IX_name_tenant for users),
        // CreateIndex(for audit_logs if any), DropCollection(legacy_data)
        ops.OfType<CreateCollectionOperation>().Single().Name.ShouldBe("audit_logs");
        ops.OfType<DropCollectionOperation>().Single().Name.ShouldBe("legacy_data");
        ops.OfType<DropIndexOperation>().Single().IndexName.ShouldBe("IX_old");
        ops.OfType<CreateIndexOperation>().Single().IndexName.ShouldBe("IX_name_tenant");
        ops.OfType<AlterCollectionValidatorOperation>().Single().CollectionName.ShouldBe("users");
    }
}
