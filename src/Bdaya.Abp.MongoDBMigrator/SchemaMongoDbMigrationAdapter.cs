namespace Bdaya.Abp.MongoDBMigrator;

using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Driver;

/// <summary>
/// Adapts an auto-generated <see cref="MongoMigration"/> to the runtime
/// <see cref="IMongoDbMigration"/> interface so it can be run by <see cref="DefaultMongoDbMigrator"/>.
/// </summary>
public class SchemaMongoDbMigrationAdapter<TContext> : IMongoDbMigration
    where TContext : IMigratableMongoDbContext
{
    private readonly MongoMigration _migration;
    private readonly IMongoOperationExecutor _executor;
    private readonly IReadOnlyList<MongoMigrationOperation> _upOps;
    private readonly IReadOnlyList<MongoMigrationOperation> _downOps;

    public SchemaMongoDbMigrationAdapter(
        MongoMigration migration,
        int version,
        IMongoOperationExecutor executor)
    {
        _migration = migration;
        _executor = executor;
        Version = version;
        _upOps = migration.GetUpOperations();
        _downOps = migration.GetDownOperations();

        // Extract migration ID from attribute
        var attr = migration.GetType()
            .GetCustomAttributes(typeof(MongoMigrationAttribute), false)
            .OfType<MongoMigrationAttribute>()
            .FirstOrDefault();
        Name = attr?.MigrationId ?? migration.GetType().Name;
    }

    public int Version { get; }
    public string Name { get; }
    public Type ContextType => typeof(TContext);

    /// <summary>DDL operations that cannot run in a transaction.</summary>
    public async Task BeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session)
    {
        var ddlOps = _upOps.Where(op => _executor.IsDdlOperation(op)).ToList();
        if (ddlOps.Count > 0)
            await _executor.ExecuteOperations(context.Database, session, ddlOps);
    }

    /// <summary>Non-DDL operations that can run in a transaction.</summary>
    public async Task Execute(IMigratableMongoDbContext context, IClientSessionHandle session)
    {
        var dmlOps = _upOps.Where(op => !_executor.IsDdlOperation(op)).ToList();
        if (dmlOps.Count > 0)
            await _executor.ExecuteOperations(context.Database, session, dmlOps);
    }

    /// <summary>Roll back non-DDL operations.</summary>
    public async Task Rollback(IMigratableMongoDbContext context, IClientSessionHandle session)
    {
        var dmlOps = _downOps.Where(op => !_executor.IsDdlOperation(op)).ToList();
        if (dmlOps.Count > 0)
            await _executor.ExecuteOperations(context.Database, session, dmlOps);
    }

    /// <summary>Roll back DDL operations.</summary>
    public async Task RollbackBeforeExecute(IMigratableMongoDbContext context, IClientSessionHandle session)
    {
        var ddlOps = _downOps.Where(op => _executor.IsDdlOperation(op)).ToList();
        if (ddlOps.Count > 0)
            await _executor.ExecuteOperations(context.Database, session, ddlOps);
    }
}
