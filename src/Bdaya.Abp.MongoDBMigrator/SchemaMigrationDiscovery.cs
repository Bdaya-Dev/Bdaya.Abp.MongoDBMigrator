namespace Bdaya.Abp.MongoDBMigrator;

using Bdaya.Abp.MongoDBMigrator.Schema;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

/// <summary>
/// Extension methods to discover and register auto-generated <see cref="MongoMigration"/>
/// classes as <see cref="IMongoDbMigration"/> implementations.
/// </summary>
public static class SchemaMigrationDiscovery
{
    /// <summary>
    /// Scans assemblies for <see cref="MongoMigration"/> subclasses with
    /// <see cref="MongoMigrationAttribute"/> and registers them as <see cref="IMongoDbMigration"/>
    /// via <see cref="SchemaMongoDbMigrationAdapter{TContext}"/>.
    /// </summary>
    /// <typeparam name="TContext">The context type these migrations apply to.</typeparam>
    /// <param name="services">Service collection.</param>
    /// <param name="assemblies">Assemblies to scan. If empty, scans the calling assembly.</param>
    public static IServiceCollection AddMongoSchemaMigrations<TContext>(
        this IServiceCollection services,
        params Assembly[] assemblies)
        where TContext : IMigratableMongoDbContext
    {
        if (assemblies.Length == 0)
            assemblies = [Assembly.GetCallingAssembly()];

        var migrationTypes = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t.IsSubclassOf(typeof(MongoMigration)) && !t.IsAbstract)
            .Select(t =>
            {
                var attr = t.GetCustomAttribute<MongoMigrationAttribute>();
                return new { Type = t, Id = attr?.MigrationId };
            })
            .Where(x => x.Id is not null)
            .OrderBy(x => x.Id)
            .ToList();

        // Assign sequential version numbers based on sorted migration IDs (timestamp order)
        for (var i = 0; i < migrationTypes.Count; i++)
        {
            var migType = migrationTypes[i];
            var version = i; // 0-based to match existing convention

            services.AddScoped<IMongoDbMigration>(sp =>
            {
                var migration = (MongoMigration)Activator.CreateInstance(migType.Type)!;
                var executor = sp.GetRequiredService<IMongoOperationExecutor>();
                return new SchemaMongoDbMigrationAdapter<TContext>(migration, version, executor);
            });
        }

        // Register the operation executor if not already registered
        services.AddSingleton<IMongoOperationExecutor, MongoOperationExecutor>();

        return services;
    }
}
