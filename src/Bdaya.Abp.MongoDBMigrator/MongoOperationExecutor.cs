namespace Bdaya.Abp.MongoDBMigrator;

using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

/// <summary>
/// Executes <see cref="MongoMigrationOperation"/>s against a MongoDB database.
/// Separates DDL operations (non-transactional) from DML operations (transactional).
/// </summary>
public interface IMongoOperationExecutor
{
    /// <summary>
    /// Execute all operations against the database. DDL operations (collection/index creation)
    /// run outside the session transaction; RunCommand runs inside.
    /// </summary>
    Task ExecuteOperations(
        IMongoDatabase database,
        IClientSessionHandle session,
        IReadOnlyList<MongoMigrationOperation> operations,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true if the operation is a DDL operation that cannot run inside a transaction.
    /// </summary>
    bool IsDdlOperation(MongoMigrationOperation operation);
}

public class MongoOperationExecutor(ILogger<MongoOperationExecutor> logger) : IMongoOperationExecutor
{
    public bool IsDdlOperation(MongoMigrationOperation operation) => operation is
        CreateCollectionOperation or
        DropCollectionOperation or
        RenameCollectionOperation or
        CreateIndexOperation or
        DropIndexOperation;

    public async Task ExecuteOperations(
        IMongoDatabase database,
        IClientSessionHandle session,
        IReadOnlyList<MongoMigrationOperation> operations,
        CancellationToken cancellationToken = default)
    {
        foreach (var operation in operations)
        {
            logger.LogDebug("Executing operation: {OperationType}", operation.GetType().Name);
            await ExecuteOperation(database, session, operation, cancellationToken);
        }
    }

    private async Task ExecuteOperation(
        IMongoDatabase database,
        IClientSessionHandle session,
        MongoMigrationOperation operation,
        CancellationToken cancellationToken)
    {
        switch (operation)
        {
            case CreateCollectionOperation op:
                await ExecuteCreateCollection(database, op, cancellationToken);
                break;
            case DropCollectionOperation op:
                await ExecuteDropCollection(database, op, cancellationToken);
                break;
            case RenameCollectionOperation op:
                await ExecuteRenameCollection(database, op, cancellationToken);
                break;
            case AlterCollectionValidatorOperation op:
                await ExecuteAlterValidator(database, op, cancellationToken);
                break;
            case AlterCollectionChangeStreamOperation op:
                await ExecuteAlterChangeStream(database, op, cancellationToken);
                break;
            case AlterCollectionTtlOperation op:
                await ExecuteAlterTtl(database, op, cancellationToken);
                break;
            case CreateIndexOperation op:
                await ExecuteCreateIndex(database, op, cancellationToken);
                break;
            case DropIndexOperation op:
                await ExecuteDropIndex(database, op, cancellationToken);
                break;
            case AlterIndexOperation op:
                await ExecuteAlterIndex(database, op, cancellationToken);
                break;
            case RunCommandOperation op:
                await ExecuteRunCommand(database, op, cancellationToken);
                break;
            default:
                throw new NotSupportedException($"Unknown operation type: {operation.GetType().Name}");
        }
    }

    private async Task ExecuteCreateCollection(IMongoDatabase db, CreateCollectionOperation op, CancellationToken ct)
    {
        logger.LogInformation("Creating collection '{CollectionName}'", op.Name);

        var options = new CreateCollectionOptions();

        if (op.IsCapped)
        {
            options.Capped = true;
            options.MaxSize = op.CappedSize;
            options.MaxDocuments = op.CappedMax;
        }

        if (op.TimeSeries is { } ts)
        {
            options.TimeSeriesOptions = new MongoDB.Driver.TimeSeriesOptions(
                ts.TimeField,
                ts.MetaField,
                ts.Granularity switch
                {
                    Schema.TimeSeriesGranularity.Seconds => MongoDB.Driver.TimeSeriesGranularity.Seconds,
                    Schema.TimeSeriesGranularity.Minutes => MongoDB.Driver.TimeSeriesGranularity.Minutes,
                    Schema.TimeSeriesGranularity.Hours => MongoDB.Driver.TimeSeriesGranularity.Hours,
                    _ => MongoDB.Driver.TimeSeriesGranularity.Seconds
                });
        }

        if (op.Collation is { } col)
        {
            options.Collation = new Collation(col.Locale, strength: (CollationStrength?)col.Strength);
        }

        if (op.ChangeStreamPreAndPostImages)
        {
            options.ChangeStreamPreAndPostImagesOptions = new ChangeStreamPreAndPostImagesOptions { Enabled = true };
        }

        await db.CreateCollectionAsync(op.Name, options, ct);

        // ClusteredIndex must be set via raw command since the driver options class may not expose it
        if (op.ClusteredIndex is { } ci)
        {
            var cmd = new BsonDocument
            {
                { "collMod", op.Name },
                { "clusteredIndex", new BsonDocument
                    {
                        { "key", new BsonDocument("_id", 1) },
                        { "unique", ci.Unique },
                        { "name", ci.Name ?? "_id_" }
                    }
                }
            };
            await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
        }

        // Validator options applied via collMod after creation
        if (op.Validator is not null)
        {
            var cmd = new BsonDocument("collMod", op.Name);
            cmd["validator"] = op.Validator;
            if (op.ValidatorLevel.HasValue)
                cmd["validationLevel"] = op.ValidatorLevel.Value.ToString().ToLowerInvariant();
            if (op.ValidatorAction.HasValue)
                cmd["validationAction"] = op.ValidatorAction.Value.ToString().ToLowerInvariant();
            await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
        }
    }

    private async Task ExecuteDropCollection(IMongoDatabase db, DropCollectionOperation op, CancellationToken ct)
    {
        logger.LogInformation("Dropping collection '{CollectionName}'", op.Name);
        await db.DropCollectionAsync(op.Name, ct);
    }

    private async Task ExecuteRenameCollection(IMongoDatabase db, RenameCollectionOperation op, CancellationToken ct)
    {
        logger.LogInformation("Renaming collection '{OldName}' -> '{NewName}'", op.OldName, op.NewName);
        await db.RenameCollectionAsync(op.OldName, op.NewName, cancellationToken: ct);
    }

    private async Task ExecuteAlterValidator(IMongoDatabase db, AlterCollectionValidatorOperation op, CancellationToken ct)
    {
        logger.LogInformation("Altering validator on '{CollectionName}'", op.CollectionName);

        var cmd = new BsonDocument("collMod", op.CollectionName);
        if (op.NewValidator is not null)
            cmd["validator"] = op.NewValidator;
        else
            cmd["validator"] = new BsonDocument();

        if (op.NewValidationLevel.HasValue)
            cmd["validationLevel"] = op.NewValidationLevel.Value.ToString().ToLowerInvariant();
        if (op.NewValidationAction.HasValue)
            cmd["validationAction"] = op.NewValidationAction.Value.ToString().ToLowerInvariant();

        await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
    }

    private async Task ExecuteAlterChangeStream(IMongoDatabase db, AlterCollectionChangeStreamOperation op, CancellationToken ct)
    {
        logger.LogInformation("Altering change stream on '{CollectionName}': enabled={Enabled}", op.CollectionName, op.Enabled);

        var cmd = new BsonDocument
        {
            { "collMod", op.CollectionName },
            { "changeStreamPreAndPostImages", new BsonDocument("enabled", op.Enabled) }
        };

        await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
    }

    private async Task ExecuteAlterTtl(IMongoDatabase db, AlterCollectionTtlOperation op, CancellationToken ct)
    {
        logger.LogInformation("Altering TTL on '{CollectionName}': expireAfterSeconds={Seconds}", op.CollectionName, op.ExpireAfterSeconds);

        var cmd = new BsonDocument
        {
            { "collMod", op.CollectionName },
            { "expireAfterSeconds", op.ExpireAfterSeconds }
        };

        await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
    }

    private async Task ExecuteCreateIndex(IMongoDatabase db, CreateIndexOperation op, CancellationToken ct)
    {
        logger.LogInformation("Creating index '{IndexName}' on '{CollectionName}'", op.IndexName, op.CollectionName);

        var collection = db.GetCollection<BsonDocument>(op.CollectionName);

        var indexKeys = new BsonDocumentIndexKeysDefinition<BsonDocument>(op.KeySpec);
        var options = new CreateIndexOptions<BsonDocument>
        {
            Name = op.IndexName,
            Unique = op.IsUnique ? true : null,
            Sparse = op.IsSparse ? true : null,
            Hidden = op.IsHidden ? true : null,
        };

        if (op.ExpireAfterSeconds.HasValue)
            options.ExpireAfter = TimeSpan.FromSeconds(op.ExpireAfterSeconds.Value);

        if (op.PartialFilterExpression is not null)
            options.PartialFilterExpression = new BsonDocumentFilterDefinition<BsonDocument>(op.PartialFilterExpression);

        if (op.Collation is { } col)
            options.Collation = new Collation(col.Locale, strength: (CollationStrength?)col.Strength);

        if (op.WildcardProjection is not null)
            options.WildcardProjection = new BsonDocumentProjectionDefinition<BsonDocument>(op.WildcardProjection);

        var indexModel = new CreateIndexModel<BsonDocument>(indexKeys, options);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: ct);
    }

    private async Task ExecuteDropIndex(IMongoDatabase db, DropIndexOperation op, CancellationToken ct)
    {
        logger.LogInformation("Dropping index '{IndexName}' on '{CollectionName}'", op.IndexName, op.CollectionName);

        var collection = db.GetCollection<BsonDocument>(op.CollectionName);
        await collection.Indexes.DropOneAsync(op.IndexName, ct);
    }

    private async Task ExecuteAlterIndex(IMongoDatabase db, AlterIndexOperation op, CancellationToken ct)
    {
        logger.LogInformation("Altering index '{IndexName}' on '{CollectionName}'", op.IndexName, op.CollectionName);

        if (op.Hidden.HasValue)
        {
            var cmd = new BsonDocument
            {
                { "collMod", op.CollectionName },
                { "index", new BsonDocument { { "name", op.IndexName }, { "hidden", op.Hidden.Value } } }
            };
            await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
        }

        if (op.ExpireAfterSeconds.HasValue)
        {
            var cmd = new BsonDocument
            {
                { "collMod", op.CollectionName },
                { "index", new BsonDocument { { "name", op.IndexName }, { "expireAfterSeconds", op.ExpireAfterSeconds.Value } } }
            };
            await db.RunCommandAsync<BsonDocument>(cmd, cancellationToken: ct);
        }
    }

    private async Task ExecuteRunCommand(IMongoDatabase db, RunCommandOperation op, CancellationToken ct)
    {
        logger.LogInformation("Running command: {Command}", op.Command.ToJson());
        await db.RunCommandAsync<BsonDocument>(op.Command, cancellationToken: ct);
    }
}
