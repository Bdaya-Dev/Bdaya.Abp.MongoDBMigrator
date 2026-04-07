namespace Bdaya.Abp.MongoDBMigrator.Design.Tests;

using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;
using Shouldly;
using Xunit;

public class MongoMigrationsScaffolderTests
{
    private readonly MongoMigrationsScaffolder _scaffolder = new();

    private static MongoDbSchemaModel BuildModel(Action<MongoModelBuilder> configure)
    {
        var builder = new MongoModelBuilder();
        configure(builder);
        return builder.Build();
    }

    [Fact]
    public void ScaffoldMigration_InitialMigration_GeneratesAllFiles()
    {
        var model = BuildModel(b =>
        {
            b.Collection("users", c =>
                c.HasIndex("IX_email", i => i.Key("email").IsUnique()));
        });

        var result = _scaffolder.ScaffoldMigration("InitialCreate", model, rootNamespace: "MyApp.Migrations");

        result.MigrationId.ShouldEndWith("_InitialCreate");
        result.MigrationCode.ShouldContain("class InitialCreate : MongoMigration");
        result.MigrationCode.ShouldContain("protected override void Up(MongoMigrationBuilder mb)");
        result.MigrationCode.ShouldContain("protected override void Down(MongoMigrationBuilder mb)");
        result.MigrationCode.ShouldContain("CreateCollection");
        result.MigrationCode.ShouldContain("CreateIndex");
        result.MetadataCode.ShouldContain("MongoMigrationAttribute");
        result.SnapshotCode.ShouldContain("MongoModelSnapshot");
        result.SnapshotCode.ShouldContain("\"users\"");
        result.SnapshotFileName.ShouldBe("MongoModelSnapshot.cs");
    }

    [Fact]
    public void ScaffoldMigration_WithPreviousSnapshot_DiffsBothDirections()
    {
        var lastSnapshot = new TestSnapshot(b =>
        {
            b.Collection("users", c =>
                c.HasIndex("IX_email", i => i.Key("email").IsUnique()));
        });

        var currentModel = BuildModel(b =>
        {
            b.Collection("users", c =>
            {
                c.HasIndex("IX_email", i => i.Key("email").IsUnique());
                c.HasIndex("IX_name", i => i.Key("name"));
            });
        });

        var result = _scaffolder.ScaffoldMigration("AddNameIndex", currentModel, lastSnapshot, rootNamespace: "MyApp.Migrations");

        // Up should have CreateIndex
        result.MigrationCode.ShouldContain("CreateIndex");
        // Down should have DropIndex
        result.MigrationCode.ShouldContain("DropIndex");
        // Snapshot should have both indexes
        result.SnapshotCode.ShouldContain("IX_email");
        result.SnapshotCode.ShouldContain("IX_name");
    }

    [Fact]
    public void ScaffoldMigration_NoChanges_GeneratesEmptyMigration()
    {
        var snapshot = new TestSnapshot(b =>
        {
            b.Collection("users");
        });

        var model = BuildModel(b => b.Collection("users"));

        var result = _scaffolder.ScaffoldMigration("NoOp", model, snapshot, rootNamespace: "App");

        result.MigrationCode.ShouldContain("protected override void Up(MongoMigrationBuilder mb)");
        // Should not contain any operation calls
        result.MigrationCode.ShouldNotContain("CreateCollection");
        result.MigrationCode.ShouldNotContain("DropCollection");
    }

    [Fact]
    public void ScaffoldMigration_CustomSnapshotName_UsedInOutput()
    {
        var model = BuildModel(b => b.Collection("users"));

        var result = _scaffolder.ScaffoldMigration("Init", model, snapshotTypeName: "InvoraModelSnapshot");

        result.SnapshotCode.ShouldContain("class InvoraModelSnapshot : MongoModelSnapshot");
        result.SnapshotFileName.ShouldBe("InvoraModelSnapshot.cs");
    }

    [Fact]
    public void ScaffoldMigration_ImmutableChange_ProducesWarnings()
    {
        var lastSnapshot = new TestSnapshot(b =>
        {
            b.Collection("logs", c => c.IsCapped(1024));
        });

        var currentModel = BuildModel(b =>
        {
            b.Collection("logs"); // removed capped
        });

        var result = _scaffolder.ScaffoldMigration("RemoveCapped", currentModel, lastSnapshot);

        result.Warnings.ShouldNotBeEmpty();
        result.Warnings.ShouldContain(w => w.Contains("capped"));
    }

    [Fact]
    public void ScaffoldMigration_MigrationFileNames_CorrectFormat()
    {
        var model = BuildModel(b => b.Collection("x"));
        var result = _scaffolder.ScaffoldMigration("MyMigration", model);

        result.MigrationFileName.ShouldEndWith("_MyMigration.cs");
        result.MetadataFileName.ShouldEndWith("_MyMigration.Designer.cs");
    }

    // Helper: test snapshot
    private class TestSnapshot(Action<MongoModelBuilder> configure) : MongoModelSnapshot
    {
        public override void BuildModel(MongoModelBuilder builder) => configure(builder);
    }
}
