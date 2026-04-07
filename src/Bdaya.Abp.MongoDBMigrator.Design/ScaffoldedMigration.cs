namespace Bdaya.Abp.MongoDBMigrator.Design;

/// <summary>
/// Represents the output of scaffolding a migration — three generated C# files.
/// </summary>
public class ScaffoldedMigration
{
    /// <summary>Migration ID (e.g. "20260407120000_AddEmailIndex").</summary>
    public required string MigrationId { get; init; }

    /// <summary>The main migration class with Up()/Down() methods.</summary>
    public required string MigrationCode { get; init; }

    /// <summary>The designer metadata file (BuildTargetModel).</summary>
    public required string MetadataCode { get; init; }

    /// <summary>The updated model snapshot file.</summary>
    public required string SnapshotCode { get; init; }

    /// <summary>Warnings generated during diff (e.g. immutable property changes).</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>Suggested file name for the migration file (without path).</summary>
    public string MigrationFileName => $"{MigrationId}.cs";

    /// <summary>Suggested file name for the metadata file (without path).</summary>
    public string MetadataFileName => $"{MigrationId}.Designer.cs";

    /// <summary>Suggested file name for the snapshot file (without path).</summary>
    public string SnapshotFileName { get; init; } = "MongoModelSnapshot.cs";
}
