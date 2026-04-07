# Bdaya.Abp.MongoDBMigrator

An ABP Module that provides versioned MongoDB schema migrations, similar to EF Core Migrations.

Can be used in applications or modules.

## Project Structure

```
Bdaya.Abp.MongoDBMigrator/
├── Bdaya.Abp.MongoDBMigrator.slnx    # Solution file (XML format)
├── Directory.Build.props              # Shared build properties
├── src/
│   ├── Bdaya.Abp.MongoDBMigrator/         # Runtime library (NuGet)
│   │   ├── Schema/                        # Model builder, snapshot types
│   │   ├── Operations/                    # Migration operation types
│   │   └── Diff/                          # Model differ
│   ├── Bdaya.Abp.MongoDBMigrator.Design/  # Design-time code gen & scaffolder
│   └── Bdaya.Abp.MongoDBMigrator.Cli/     # CLI dotnet tool
└── tests/
    ├── Bdaya.Abp.MongoDBMigrator.Tests/        # Runtime integration tests
    └── Bdaya.Abp.MongoDBMigrator.Design.Tests/ # Design-time unit tests
```

# Add the module as a dependency
1. Import via nuget: https://www.nuget.org/packages/Bdaya.Abp.MongoDBMigrator/
2. in your `.MongoDB` module, depend on it: `[DependsOn(typeof(BdayaAbpMongoDBMigratorModule))]`
# How to use:
## 1. Make your contexts migratable
Implement `IMigratableMongoDbContext` in your contexts:

```csharp
using Bdaya.Abp.MongoDBMigrator;

public class MyDBContext : AbpMongoDbContext, IMigratableMongoDbContext
{
    //your usual collections...

    //Define a context Id to be persisted in the database to uniquely identify the
    //current version of the context
    public string ContextId { get; } = "MyContext";
    //This collection stores version history of all contexts
    public IMongoCollection<MigrationHistoryEntry> MigrationHistory => Collection<MigrationHistoryEntry>();
    
    protected override void CreateModel(IMongoModelBuilder modelBuilder) 
    {
        //This configures the `MigrationHistory` collection to be named "_MigrationHistory"
        modelBuilder.ConfigureMigrations();
        //your usual configuration...
    }
}
```

## 2. Define your migrations

In your `.MongoDB` layer project, create a folder that contains all your migrations (similar to EF).

Each migration has 4 lifecycle methods:
- **`BeforeExecute`** — Non-transactional. For DDL ops (indexes, collection creation). Should be idempotent.
- **`Execute`** — Transactional. Main migration logic (data changes).
- **`Rollback`** — Transactional. Reverts `Execute`.
- **`RollbackBeforeExecute`** — Non-transactional. Reverts `BeforeExecute`.

```csharp 
public class MyDBContext_Initial_V0 : MongoDbMigrationBase<MyDBContext>, IScopedDependency
{
    /// Sequential version number (0, 1, 2, ...). Must be contiguous — gaps are rejected.
    public override int Version => 0;

    /// Name defaults to the class name ("MyDBContext_Initial_V0").
    /// Override to provide a custom friendly name:
    // public override string Name => "Initial";

    public override async Task BeforeExecute(MyDBContext context, IClientSessionHandle session)
    {
        // Non-transactional: create indexes, collections, etc.
    }

    public override async Task Execute(MyDBContext context, IClientSessionHandle session)
    {
        // Transactional: insert/update data
    }

    public override async Task Rollback(MyDBContext context, IClientSessionHandle session)
    {
        // Transactional: revert data changes from Execute
    }

    public override async Task RollbackBeforeExecute(MyDBContext context, IClientSessionHandle session)
    {
        // Non-transactional: drop indexes, etc.
    }
}
```

## 3. Change your auto generated SchemaMigrator file
All startup projects come with a predefined SchemaMigrator class for MongoDB `MongoDb[PROJECTNAME]DbSchemaMigrator`, change it like this:
1. get the migrator instance via Dependency Injection
```csharp
private readonly IMongoDbMigrator _migrator;    

public MongoDbMyProjectDbSchemaMigrator(IMongoDbMigrator migrator, /*your other imports...*/)
{
    //your other assignments...
    _migrator = migrator;
}
```
2. call the migrator
```csharp
public async Task MigrateAsync()
{
    //other migration code...
    //add this to the very bottom
    await _migrator.MigrateFromConfig(dbContexts.OfType<IMigratableMongoDbContext>());
}
```

## 4. Configure the migration behavior
In your `.DBMigrator` module, you can control how the migration is going to work.
This package supports 3 behaviors:
* `Up`: upgrades the database to the latest version
* `Down`: downgrades the database **one** version lower
* `Version`: updates the database (either by upgrading or downgrading) to a specific version

Configure via `MongoDbMigratorOptions` in your `[ProjectName]DbMigratorModule.ConfigureServices`:

```csharp
//configure dynamically by using appsettings.json
var section = context.Services.GetConfiguration().GetSection("Migrations");
Configure<MongoDbMigratorOptions>(section);
//OR configure statically
Configure<MongoDbMigratorOptions>(opt =>
{
    // supports Up, Down or Version
    opt.Behavior = MigratorBehavior.Up;

    // the context Ids to include in migration, if set to null or empty, will migrate all contexts
    opt.ContextIds = new() { "MyContext", "MyOtherContext" }; 

    // only usable when behavior is set to Version
    //opt.Version = 5; 
});
```

## 5. Dry-run (preview pending migrations)

```csharp
var pending = await _migrator.GetPendingMigrations(context);
// Returns IReadOnlyList<PendingMigration> with Version, Name, and Direction
```

### Notes:
1. **`BeforeExecute`** runs outside a transaction (suitable for index operations that MongoDB can't run inside transactions). **`Execute`** runs inside a transaction, so failures are rolled back automatically.
2. You can define any number of migrations for any number of contexts.
3. Migration versions must be contiguous integers starting from 0 (no gaps). Duplicate versions are rejected at runtime.
4. A single migration can handle multiple contexts by implementing `IMongoDbMigration` directly instead of using `MongoDbMigrationBase<TContext>`.
5. **`Name`** defaults to the class name (like EF Core). Use a descriptive class naming convention such as `Context_V0_InitialSchema`. Override `Name` if you need a different display name.

---

# Schema-Based Migrations (EF Core-style)

In addition to the manual migration approach above, this package provides a **design-time scaffolding system** similar to EF Core Migrations — define your desired schema model, and migrations are auto-generated by diffing snapshots.

## Packages

| Package | Purpose |
|---------|---------|
| `Bdaya.Abp.MongoDBMigrator` | Runtime: migrator, operations, model types |
| `Bdaya.Abp.MongoDBMigrator.Design` | Design-time: code generator, differ, scaffolder |
| `Bdaya.Abp.MongoDBMigrator.Cli` | CLI tool: `dotnet-mongo-migrate add`, `list`, `remove` |

## 1. Define your schema model

Create a class implementing `IMongoSchemaModelProvider` that describes the desired state of your MongoDB collections and indexes:

```csharp
using Bdaya.Abp.MongoDBMigrator;
using Bdaya.Abp.MongoDBMigrator.Schema;
using MongoDB.Bson;

public class MySchemaModelProvider : IMongoSchemaModelProvider
{
    public void BuildModel(MongoModelBuilder builder)
    {
        builder.Collection("users", c =>
        {
            c.HasIndex("IX_email", i => i.Key("email").IsUnique());
            c.HasIndex("IX_name_search", i => i.Key("firstName").Key("lastName"));
            c.HasValidator(
                BsonDocument.Parse(@"{ ""bsonType"": ""object"", ""required"": [""email""] }"),
                ValidationLevel.Strict);
            c.HasChangeStreamPreAndPostImages();
        });

        builder.Collection("orders", c =>
        {
            c.HasIndex("IX_userId", i => i.Key("userId"));
            c.HasIndex("IX_createdAt", i => i.Key("createdAt", IndexDirection.Descending));
        });

        builder.Collection("sessions", c =>
        {
            c.HasIndex("IX_ttl", i => i.Key("createdAt").ExpireAfter(3600));
        });

        builder.Collection("audit_logs", c =>
        {
            c.IsCapped(10485760, max: 50000);
        });

        builder.Collection("metrics", c =>
        {
            c.HasTimeSeries("timestamp", metaField: "source", granularity: TimeSeriesGranularity.Minutes);
        });
    }
}
```

### Fluent API Reference

**Collection options:**
- `IsCapped(size, max?)` — Capped collection
- `HasTimeSeries(timeField, metaField?, granularity?)` — Time series collection
- `HasCollation(locale, strength?)` — Default collation
- `HasClusteredIndex(name?)` — Clustered index on `_id`
- `HasChangeStreamPreAndPostImages()` — Enable change stream images
- `HasValidator(schema, level?, action?)` — JSON schema validation

**Index options:**
- `Key(field, direction?)` — Add key field (Ascending/Descending/Hashed/Text)
- `IsUnique()` / `IsSparse()` / `IsHidden()`
- `ExpireAfter(seconds)` — TTL index
- `HasPartialFilter(bsonDoc)` — Partial filter expression
- `HasCollation(locale, strength?)` — Index-level collation
- `HasWildcardProjection(bsonDoc)` — Wildcard index projection

## 2. Scaffold migrations with the CLI

Install the CLI tool:

```bash
dotnet tool install --global Bdaya.Abp.MongoDBMigrator.Cli
```

Scaffold a migration:

```bash
# From your .MongoDB project directory
dotnet-mongo-migrate add InitialCreation

# Or specify the project explicitly
dotnet-mongo-migrate add AddEmailIndex --project ./src/MyApp.MongoDB/MyApp.MongoDB.csproj
```

This generates three files in the `Migrations/` directory:
- `20260407120000_AddEmailIndex.cs` — Up/Down operations (editable)
- `20260407120000_AddEmailIndex.Designer.cs` — Metadata + target model snapshot
- `MongoModelSnapshot.cs` — Current model state (regenerated each time)

Other CLI commands:

```bash
dotnet-mongo-migrate list                    # List discovered migrations
dotnet-mongo-migrate remove                  # Remove the last migration
dotnet-mongo-migrate add MyMigration --verbose  # Show detailed output
```

## 3. Register schema migrations at startup

In your module configuration, register the auto-generated migrations:

```csharp
using Bdaya.Abp.MongoDBMigrator;

// In your module's ConfigureServices:
context.Services.AddMongoSchemaMigrations<IMyMongoDbContext>(typeof(MyModule).Assembly);
```

This scans for `MongoMigration` subclasses with `[MongoMigrationAttribute]`, assigns sequential version numbers based on timestamp order, and registers them as `IMongoDbMigration` instances.

## Operation Types

The differ automatically generates these operations:

| Operation | What it does | Transactional? |
|-----------|-------------|----------------|
| `CreateCollection` | Creates a new collection with all options | No (DDL) |
| `DropCollection` | Drops a collection (destructive) | No (DDL) |
| `RenameCollection` | Renames a collection | No (DDL) |
| `AlterCollectionValidator` | Changes JSON schema validation | Yes |
| `AlterCollectionChangeStream` | Toggles pre/post images | Yes |
| `AlterCollectionTtl` | Changes collection TTL | Yes |
| `CreateIndex` | Creates a new index | No (DDL) |
| `DropIndex` | Drops an index | No (DDL) |
| `AlterIndex` | Changes mutable index properties (hidden, TTL) | Yes |
| `RunCommand` | Escape hatch: arbitrary MongoDB command | Yes |

### How the differ works

When you change your `IMongoSchemaModelProvider` and scaffold a new migration, the differ:

1. **Added collections** → `CreateCollection` + `CreateIndex` for each index
2. **Removed collections** → `DropCollection` (marked destructive)
3. **Modified collections**:
   - Validator changes → `AlterCollectionValidator`
   - Change stream toggle → `AlterCollectionChangeStream`
   - Index key/uniqueness/sparseness changes → `DropIndex` + `CreateIndex` (recreate)
   - Index TTL/hidden changes → `AlterIndex` (in-place modify)
   - Immutable properties (capped, time series, clustered index) → **warning** (cannot change after creation)

## Mixing Manual and Schema Migrations

You can use both approaches in the same project:
- **Manual migrations** (`MongoDbMigrationBase<TContext>`) for complex data transformations
- **Schema migrations** (`MongoMigration` via CLI) for index/collection DDL changes

Both are registered as `IMongoDbMigration` and run by the same `DefaultMongoDbMigrator`.
