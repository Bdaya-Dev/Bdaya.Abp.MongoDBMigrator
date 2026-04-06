# Bdaya.Abp.MongoDBMigrator

An ABP Module that provides versioned MongoDB schema migrations, similar to EF Core Migrations.

Can be used in applications or modules.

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
