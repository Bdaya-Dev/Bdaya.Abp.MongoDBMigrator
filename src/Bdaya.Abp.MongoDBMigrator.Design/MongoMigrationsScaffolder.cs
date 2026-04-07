namespace Bdaya.Abp.MongoDBMigrator.Design;

using Bdaya.Abp.MongoDBMigrator.Diff;
using Bdaya.Abp.MongoDBMigrator.Schema;

public interface IMongoMigrationsScaffolder
{
    ScaffoldedMigration ScaffoldMigration(
        string migrationName,
        MongoDbSchemaModel currentModel,
        MongoModelSnapshot? lastSnapshot = null,
        string? rootNamespace = null,
        string? snapshotTypeName = null);
}

public class MongoMigrationsScaffolder : IMongoMigrationsScaffolder
{
    private readonly IMongoModelDiffer _differ;
    private readonly IMongoMigrationCodeGenerator _codeGenerator;
    private readonly IMongoMigrationIdGenerator _idGenerator;

    public MongoMigrationsScaffolder()
        : this(new MongoModelDiffer(), new CSharpMongoMigrationGenerator(), new MongoMigrationIdGenerator())
    {
    }

    public MongoMigrationsScaffolder(
        IMongoModelDiffer differ,
        IMongoMigrationCodeGenerator codeGenerator,
        IMongoMigrationIdGenerator idGenerator)
    {
        _differ = differ;
        _codeGenerator = codeGenerator;
        _idGenerator = idGenerator;
    }

    public ScaffoldedMigration ScaffoldMigration(
        string migrationName,
        MongoDbSchemaModel currentModel,
        MongoModelSnapshot? lastSnapshot = null,
        string? rootNamespace = null,
        string? snapshotTypeName = null)
    {
        var lastModel = lastSnapshot?.CreateModel();
        var migrationId = _idGenerator.GenerateId(migrationName);
        var snapshotName = snapshotTypeName ?? "MongoModelSnapshot";

        // Get differ (may also be MongoModelDiffer with warnings)
        var differ = _differ as MongoModelDiffer ?? new MongoModelDiffer();
        
        var upOperations = differ.GetDifferences(lastModel, currentModel);
        var downOperations = differ.GetDifferences(currentModel, lastModel);

        // Generate code
        var migrationCode = _codeGenerator.GenerateMigration(
            rootNamespace, migrationName, upOperations, downOperations);

        var metadataCode = _codeGenerator.GenerateMetadata(
            rootNamespace, migrationName, migrationId, currentModel);

        var snapshotCode = _codeGenerator.GenerateSnapshot(
            rootNamespace, snapshotName, currentModel);

        return new ScaffoldedMigration
        {
            MigrationId = migrationId,
            MigrationCode = migrationCode,
            MetadataCode = metadataCode,
            SnapshotCode = snapshotCode,
            SnapshotFileName = $"{snapshotName}.cs",
            Warnings = differ.Warnings
        };
    }
}
