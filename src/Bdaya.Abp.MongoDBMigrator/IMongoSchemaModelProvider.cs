namespace Bdaya.Abp.MongoDBMigrator;

using Bdaya.Abp.MongoDBMigrator.Schema;

/// <summary>
/// Implement this interface to define the current desired MongoDB schema model.
/// The CLI tool discovers this via reflection to generate migrations.
/// </summary>
public interface IMongoSchemaModelProvider
{
    /// <summary>
    /// Build the current desired model using the fluent builder API.
    /// </summary>
    void BuildModel(MongoModelBuilder builder);
}
