namespace Bdaya.Abp.MongoDBMigrator.Design;

using Bdaya.Abp.MongoDBMigrator.Operations;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;

public interface IMongoMigrationOperationGenerator
{
    void Generate(string builderName, IReadOnlyList<MongoMigrationOperation> operations, IndentedStringBuilder builder);
}

public class CSharpMongoOperationGenerator : IMongoMigrationOperationGenerator
{
    public void Generate(string builderName, IReadOnlyList<MongoMigrationOperation> operations, IndentedStringBuilder builder)
    {
        foreach (var operation in operations)
        {
            GenerateOperation(builderName, operation, builder);
            builder.AppendLine();
        }
    }

    private void GenerateOperation(string builderName, MongoMigrationOperation operation, IndentedStringBuilder builder)
    {
        switch (operation)
        {
            case CreateCollectionOperation op:
                GenerateCreateCollection(builderName, op, builder);
                break;
            case DropCollectionOperation op:
                GenerateDropCollection(builderName, op, builder);
                break;
            case RenameCollectionOperation op:
                GenerateRenameCollection(builderName, op, builder);
                break;
            case AlterCollectionValidatorOperation op:
                GenerateAlterValidator(builderName, op, builder);
                break;
            case AlterCollectionChangeStreamOperation op:
                GenerateAlterChangeStream(builderName, op, builder);
                break;
            case AlterCollectionTtlOperation op:
                GenerateAlterTtl(builderName, op, builder);
                break;
            case CreateIndexOperation op:
                GenerateCreateIndex(builderName, op, builder);
                break;
            case DropIndexOperation op:
                GenerateDropIndex(builderName, op, builder);
                break;
            case AlterIndexOperation op:
                GenerateAlterIndex(builderName, op, builder);
                break;
            case RunCommandOperation op:
                GenerateRunCommand(builderName, op, builder);
                break;
        }
    }

    private static void GenerateCreateCollection(string b, CreateCollectionOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.CreateCollection(");
        using (sb.Indent())
        {
            sb.AppendLine($"name: {Literal(op.Name)},");
            if (op.IsCapped)
            {
                sb.AppendLine($"capped: true,");
                if (op.CappedSize.HasValue) sb.AppendLine($"cappedSize: {op.CappedSize.Value}L,");
                if (op.CappedMax.HasValue) sb.AppendLine($"cappedMax: {op.CappedMax.Value}L,");
            }
            if (op.TimeSeries is { } ts)
            {
                sb.AppendLine($"timeSeries: new TimeSeriesOptions");
                sb.AppendLine("{");
                using (sb.Indent())
                {
                    sb.AppendLine($"TimeField = {Literal(ts.TimeField)},");
                    if (ts.MetaField is not null) sb.AppendLine($"MetaField = {Literal(ts.MetaField)},");
                    sb.AppendLine($"Granularity = TimeSeriesGranularity.{ts.Granularity},");
                }
                sb.AppendLine("},");
            }
            if (op.Collation is { } col)
            {
                sb.AppendLine($"collation: new CollationDocument {{ Locale = {Literal(col.Locale)}, Strength = {col.Strength} }},");
            }
            if (op.Validator is not null)
            {
                sb.AppendLine($"validator: BsonDocument.Parse({Literal(op.Validator.ToJson())}),");
            }
            if (op.ValidatorLevel.HasValue)
            {
                sb.AppendLine($"validationLevel: ValidationLevel.{op.ValidatorLevel},");
            }
            if (op.ValidatorAction.HasValue)
            {
                sb.AppendLine($"validationAction: ValidationAction.{op.ValidatorAction}");
            }
        }
        sb.AppendLine(");");
    }

    private static void GenerateDropCollection(string b, DropCollectionOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.DropCollection({Literal(op.Name)});");
    }

    private static void GenerateRenameCollection(string b, RenameCollectionOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.RenameCollection({Literal(op.OldName)}, {Literal(op.NewName)});");
    }

    private static void GenerateAlterValidator(string b, AlterCollectionValidatorOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.AlterCollectionValidator(");
        using (sb.Indent())
        {
            sb.AppendLine($"collection: {Literal(op.CollectionName)},");
            if (op.NewValidator is not null)
                sb.AppendLine($"validator: BsonDocument.Parse({Literal(op.NewValidator.ToJson())}),");
            else
                sb.AppendLine("validator: null,");
            if (op.NewValidationLevel.HasValue)
                sb.AppendLine($"validationLevel: ValidationLevel.{op.NewValidationLevel},");
            if (op.NewValidationAction.HasValue)
                sb.AppendLine($"validationAction: ValidationAction.{op.NewValidationAction}");
        }
        sb.AppendLine(");");
    }

    private static void GenerateAlterChangeStream(string b, AlterCollectionChangeStreamOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.AlterCollectionChangeStream({Literal(op.CollectionName)}, enabled: {Literal(op.Enabled)});");
    }

    private static void GenerateAlterTtl(string b, AlterCollectionTtlOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.AlterCollectionTtl({Literal(op.CollectionName)}, expireAfterSeconds: {op.ExpireAfterSeconds});");
    }

    private static void GenerateCreateIndex(string b, CreateIndexOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.CreateIndex(");
        using (sb.Indent())
        {
            sb.AppendLine($"collection: {Literal(op.CollectionName)},");
            sb.AppendLine($"name: {Literal(op.IndexName)},");
            sb.AppendLine($"keys: BsonDocument.Parse({Literal(op.KeySpec.ToJson())}),");
            if (op.IsUnique) sb.AppendLine("unique: true,");
            if (op.IsSparse) sb.AppendLine("sparse: true,");
            if (op.ExpireAfterSeconds.HasValue) sb.AppendLine($"expireAfterSeconds: {op.ExpireAfterSeconds.Value},");
            if (op.PartialFilterExpression is not null)
                sb.AppendLine($"partialFilter: BsonDocument.Parse({Literal(op.PartialFilterExpression.ToJson())}),");
            if (op.IsHidden) sb.AppendLine("hidden: true,");
            if (op.WildcardProjection is not null)
                sb.AppendLine($"wildcardProjection: BsonDocument.Parse({Literal(op.WildcardProjection.ToJson())})");
        }
        sb.AppendLine(");");
    }

    private static void GenerateDropIndex(string b, DropIndexOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.DropIndex({Literal(op.CollectionName)}, {Literal(op.IndexName)});");
    }

    private static void GenerateAlterIndex(string b, AlterIndexOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.AlterIndex(");
        using (sb.Indent())
        {
            sb.AppendLine($"collection: {Literal(op.CollectionName)},");
            sb.AppendLine($"name: {Literal(op.IndexName)},");
            if (op.Hidden.HasValue) sb.AppendLine($"hidden: {Literal(op.Hidden.Value)},");
            if (op.ExpireAfterSeconds.HasValue) sb.AppendLine($"expireAfterSeconds: {op.ExpireAfterSeconds.Value}");
        }
        sb.AppendLine(");");
    }

    private static void GenerateRunCommand(string b, RunCommandOperation op, IndentedStringBuilder sb)
    {
        sb.AppendLine($"{b}.RunCommand(BsonDocument.Parse({Literal(op.Command.ToJson())}));");
    }

    // ─── String literal helpers ───

    private static string Literal(string value)
        => $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";

    private static string Literal(bool value)
        => value ? "true" : "false";
}
