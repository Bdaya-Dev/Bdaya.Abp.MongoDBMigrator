namespace Bdaya.Abp.MongoDBMigrator.Schema;

using Bdaya.Abp.MongoDBMigrator.Operations;

/// <summary>
/// Base class for auto-generated schema migrations (snapshot/diff style).
/// Not to be confused with <see cref="IMongoDbMigration"/> which is for manual imperative migrations.
/// </summary>
public abstract class MongoMigration
{
    protected abstract void Up(MongoMigrationBuilder mb);
    protected abstract void Down(MongoMigrationBuilder mb);

    /// <summary>
    /// Optional: override to build the model state after this migration.
    /// Used by the designer metadata file.
    /// </summary>
    public virtual void BuildTargetModel(MongoModelBuilder builder) { }

    public IReadOnlyList<MongoMigrationOperation> GetUpOperations()
    {
        var builder = new MongoMigrationBuilder();
        Up(builder);
        return builder.Operations;
    }

    public IReadOnlyList<MongoMigrationOperation> GetDownOperations()
    {
        var builder = new MongoMigrationBuilder();
        Down(builder);
        return builder.Operations;
    }
}
