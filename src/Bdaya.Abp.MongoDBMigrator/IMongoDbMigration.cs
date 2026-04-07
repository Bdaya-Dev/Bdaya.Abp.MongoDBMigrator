namespace Bdaya.Abp.MongoDBMigrator;

using MongoDB.Driver;

/// <summary>
/// Non-generic migration interface for DI discovery.
/// Consumers should implement <see cref="IMongoDbMigration{TContext}"/> via
/// <see cref="MongoDbMigrationBase{TContext}"/> instead.
/// </summary>
public interface IMongoDbMigration
{
    /// <summary>
    /// The version this migration produces when applied.
    /// Must be a non-negative integer. Versions must be contiguous (no gaps).
    /// </summary>
    int Version { get; }

    /// <summary>
    /// Human-readable name for history/logging (e.g. "Add invoice index").
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The <see cref="IMigratableMongoDbContext"/> type this migration applies to.
    /// </summary>
    Type ContextType { get; }

    /// <summary>
    /// DDL operations (index creation, collection creation) that cannot run inside
    /// a MongoDB transaction. Inspired by Mongock's <c>@BeforeExecution</c>.
    /// Runs BEFORE <see cref="Execute"/>. Should be idempotent.
    /// </summary>
    Task BeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session);

    /// <summary>
    /// Main migration logic. Runs inside a transaction.
    /// </summary>
    Task Execute(IMigratableMongoDbContext context, IClientSessionHandle session);

    /// <summary>
    /// Reverts <see cref="Execute"/>. Runs inside a transaction.
    /// </summary>
    Task Rollback(IMigratableMongoDbContext context, IClientSessionHandle session);

    /// <summary>
    /// Reverts <see cref="BeforeExecute"/> (DDL cleanup). Non-transactional.
    /// </summary>
    Task RollbackBeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session);
}

/// <summary>
/// Strongly-typed migration interface for a specific context.
/// </summary>
public interface IMongoDbMigration<in TContext> : IMongoDbMigration
    where TContext : IMigratableMongoDbContext
{
    Task BeforeExecute(TContext context, IClientSessionHandle session);
    Task Execute(TContext context, IClientSessionHandle session);
    Task Rollback(TContext context, IClientSessionHandle session);
    Task RollbackBeforeExecute(TContext context, IClientSessionHandle session);
}
