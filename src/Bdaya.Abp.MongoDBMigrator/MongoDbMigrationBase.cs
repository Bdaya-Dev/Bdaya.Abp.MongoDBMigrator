namespace Bdaya.Abp.MongoDBMigrator;

using MongoDB.Driver;
using Volo.Abp.DependencyInjection;

/// <summary>
/// Base class for migrations. Inherit this and override only the methods you need.
/// <para>
/// <see cref="BeforeExecute"/> / <see cref="RollbackBeforeExecute"/> run outside transactions
/// (for DDL ops like index creation that MongoDB cannot run inside a transaction).
/// </para>
/// <para>
/// <see cref="Execute"/> / <see cref="Rollback"/> run inside a transaction.
/// </para>
/// </summary>
[ExposeServices(typeof(IMongoDbMigration))]
public abstract class MongoDbMigrationBase<TContext>
    : IMongoDbMigration<TContext>,
        IScopedDependency
    where TContext : IMigratableMongoDbContext
{
    public abstract int Version { get; }

    /// <summary>
    /// Human-readable migration name. Defaults to the class name.
    /// Override to provide a custom name.
    /// </summary>
    public virtual string Name => GetType().Name;

    public Type ContextType => typeof(TContext);

    // --- Strongly-typed overrides (what consumers implement) ---

    /// <summary>DDL operations (indexes, collection creation). Non-transactional, should be idempotent.</summary>
    public virtual Task BeforeExecute(TContext context, IClientSessionHandle session) => Task.CompletedTask;

    /// <summary>Main migration logic. Runs inside a transaction.</summary>
    public virtual Task Execute(TContext context, IClientSessionHandle session) => Task.CompletedTask;

    /// <summary>Reverts <see cref="Execute"/>. Runs inside a transaction.</summary>
    public virtual Task Rollback(TContext context, IClientSessionHandle session) => Task.CompletedTask;

    /// <summary>Reverts <see cref="BeforeExecute"/>. Non-transactional.</summary>
    public virtual Task RollbackBeforeExecute(TContext context, IClientSessionHandle session) => Task.CompletedTask;

    // --- Explicit interface dispatch (non-generic → generic) ---

    Task IMongoDbMigration.BeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session)
        => context is TContext casted ? BeforeExecute(casted, session) : Task.CompletedTask;

    Task IMongoDbMigration.Execute(IMigratableMongoDbContext context, IClientSessionHandle session)
        => context is TContext casted ? Execute(casted, session) : Task.CompletedTask;

    Task IMongoDbMigration.Rollback(IMigratableMongoDbContext context, IClientSessionHandle session)
        => context is TContext casted ? Rollback(casted, session) : Task.CompletedTask;

    Task IMongoDbMigration.RollbackBeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session)
        => context is TContext casted ? RollbackBeforeExecute(casted, session) : Task.CompletedTask;
}
