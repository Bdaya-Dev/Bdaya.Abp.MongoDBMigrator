namespace Bdaya.Abp.MongoDBMigrator;

using Microsoft.Extensions.DependencyInjection;

public static class MongoDBMigratorServiceCollectionExtensions
{
    /// <summary>
    /// Configures <see cref="MongoDbMigratorOptions"/>.
    /// </summary>
    public static IServiceCollection ConfigureMongoDBMigrator(
        this IServiceCollection services,
        Action<MongoDbMigratorOptions> configure)
    {
        services.Configure(configure);
        return services;
    }
}
