namespace Bdaya.Abp.MongoDBMigrator;

using Volo.Abp.MongoDB;

public static class MigratableContextExtensions
{
    /// <summary>
    /// Configures the <c>_MigrationHistory</c> collection on the model builder.
    /// Call this from <see cref="AbpMongoDbContext.CreateModel"/>.
    /// </summary>
    public static void ConfigureMigrations(this IMongoModelBuilder builder)
    {
        builder.Entity<MigrationHistoryEntry>(e =>
        {
            e.CollectionName = "_MigrationHistory";
        });
    }
}
