namespace Bdaya.Abp.MongoDBMigrator;

using MongoDB.Driver;
using Volo.Abp.MongoDB;

/// <summary>
/// Interface for ABP MongoDB contexts that support schema migrations.
/// Implement alongside <see cref="IAbpMongoDbContext"/>.
/// </summary>
public interface IMigratableMongoDbContext : IAbpMongoDbContext
{
    /// <summary>
    /// Unique identifier for this context type, used to scope migration history.
    /// </summary>
    string ContextId { get; }

    /// <summary>
    /// The migration history collection. Configure via <c>modelBuilder.ConfigureMigrations()</c>.
    /// </summary>
    IMongoCollection<MigrationHistoryEntry> MigrationHistory { get; }
}
