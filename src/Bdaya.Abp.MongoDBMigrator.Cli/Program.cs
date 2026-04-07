using System.CommandLine;
using System.CommandLine.Parsing;
using System.Diagnostics;
using System.Reflection;
using Bdaya.Abp.MongoDBMigrator;
using Bdaya.Abp.MongoDBMigrator.Design;
using Bdaya.Abp.MongoDBMigrator.Schema;

// ═══════════════════════════════════════════════
// Root command
// ═══════════════════════════════════════════════
var rootCommand = new RootCommand("MongoDB schema migration tool for Bdaya.Abp.MongoDBMigrator");

// ═══ Shared options ═══
var projectOption = new Option<string>("--project", "-p")
{
    Description = "Path to the target .csproj file"
};

var migrationsOption = new Option<string>("--migrations-dir", "-m")
{
    Description = "Directory for migration files (relative to project)",
    DefaultValueFactory = _ => "Migrations"
};

var namespaceOption = new Option<string?>("--namespace", "-n")
{
    Description = "Namespace for generated files (default: inferred from project)"
};

var snapshotNameOption = new Option<string>("--snapshot-name")
{
    Description = "Name of the snapshot class",
    DefaultValueFactory = _ => "MongoModelSnapshot"
};

var verboseOption = new Option<bool>("--verbose", "-v")
{
    Description = "Show verbose output",
    DefaultValueFactory = _ => false
};

// ═══════════════════════════════════════════════
// add command
// ═══════════════════════════════════════════════
var nameArgument = new Argument<string>("name") { Description = "Name of the migration to create" };

var addCommand = new Command("add", "Scaffold a new migration based on model changes")
{
    nameArgument,
    projectOption,
    migrationsOption,
    namespaceOption,
    snapshotNameOption,
    verboseOption
};

addCommand.SetAction(
    (parseResult) =>
    {
        var name = parseResult.GetValue(nameArgument)!;
        var projectPath = parseResult.GetValue(projectOption);
        var migrationsDir = parseResult.GetValue(migrationsOption)!;
        var ns = parseResult.GetValue(namespaceOption);
        var snapshotName = parseResult.GetValue(snapshotNameOption)!;
        var verbose = parseResult.GetValue(verboseOption);

        try
        {
            var resolvedProject = ResolveProject(projectPath);
            var projectDir = Path.GetDirectoryName(resolvedProject)!;
            var fullMigrationsDir = Path.Combine(projectDir, migrationsDir);

            if (verbose)
                Console.WriteLine($"Project: {resolvedProject}");
            if (verbose)
                Console.WriteLine($"Migrations directory: {fullMigrationsDir}");

            // 1. Build the project
            Console.WriteLine("Building project...");
            var assemblyPath = BuildAndGetAssemblyPath(resolvedProject, verbose);
            if (verbose)
                Console.WriteLine($"Assembly: {assemblyPath}");

            // 2. Load assembly and discover types
            Console.WriteLine("Loading assembly...");
            var assembly = LoadAssembly(assemblyPath);
            var modelProvider = DiscoverModelProvider(assembly);
            var lastSnapshot = DiscoverLastSnapshot(assembly);

            // 3. Build current model
            var modelBuilder = new MongoModelBuilder();
            modelProvider.BuildModel(modelBuilder);
            var currentModel = modelBuilder.Build();

            // 4. Infer namespace
            ns ??= InferNamespace(resolvedProject, migrationsDir);

            // 5. Scaffold
            Console.WriteLine("Scaffolding migration...");
            var scaffolder = new MongoMigrationsScaffolder();
            var result = scaffolder.ScaffoldMigration(
                name,
                currentModel,
                lastSnapshot,
                rootNamespace: ns,
                snapshotTypeName: snapshotName
            );

            // 6. Write files
            Directory.CreateDirectory(fullMigrationsDir);

            var migrationPath = Path.Combine(fullMigrationsDir, result.MigrationFileName);
            var metadataPath = Path.Combine(fullMigrationsDir, result.MetadataFileName);
            var snapshotPath = Path.Combine(fullMigrationsDir, result.SnapshotFileName);

            File.WriteAllText(migrationPath, result.MigrationCode);
            File.WriteAllText(metadataPath, result.MetadataCode);
            File.WriteAllText(snapshotPath, result.SnapshotCode);

            // 7. Report
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Done! Migration '{result.MigrationId}' scaffolded.");
            Console.ResetColor();
            Console.WriteLine($"  {migrationPath}");
            Console.WriteLine($"  {metadataPath}");
            Console.WriteLine($"  {snapshotPath}");

            if (result.Warnings.Count > 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\nWarnings ({result.Warnings.Count}):");
                foreach (var w in result.Warnings)
                    Console.WriteLine($"  ⚠ {w}");
                Console.ResetColor();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"Error: {ex.Message}");
            if (verbose)
                Console.Error.WriteLine(ex.StackTrace);
            Console.ResetColor();
        }
    }
);

// ═══════════════════════════════════════════════
// list command
// ═══════════════════════════════════════════════
var listCommand = new Command("list", "List migrations found in the project")
{
    projectOption,
    migrationsOption,
    verboseOption
};

listCommand.SetAction(
    (parseResult) =>
    {
        var projectPath = parseResult.GetValue(projectOption);
        var migrationsDir = parseResult.GetValue(migrationsOption)!;
        var verbose = parseResult.GetValue(verboseOption);

        try
        {
            var resolvedProject = ResolveProject(projectPath);
            var projectDir = Path.GetDirectoryName(resolvedProject)!;
            var fullMigrationsDir = Path.Combine(projectDir, migrationsDir);

            // Build and load
            var assemblyPath = BuildAndGetAssemblyPath(resolvedProject, verbose);
            var assembly = LoadAssembly(assemblyPath);

            // Find all MongoMigration types with MongoMigrationAttribute
            var migrationTypes = assembly
                .GetTypes()
                .Where(t => t.IsSubclassOf(typeof(MongoMigration)) && !t.IsAbstract)
                .Select(t =>
                {
                    var attr = t.GetCustomAttribute<MongoMigrationAttribute>();
                    return new { Type = t, Id = attr?.MigrationId ?? "unknown" };
                })
                .OrderBy(x => x.Id)
                .ToList();

            if (migrationTypes.Count == 0)
            {
                Console.WriteLine("No migrations found.");
            }
            else
            {
                Console.WriteLine($"Found {migrationTypes.Count} migration(s):");
                foreach (var m in migrationTypes)
                {
                    Console.WriteLine($"  {m.Id} ({m.Type.Name})");
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"Error: {ex.Message}");
            Console.ResetColor();
        }
    }
);

// ═══════════════════════════════════════════════
// remove command
// ═══════════════════════════════════════════════
var removeCommand = new Command("remove", "Remove the last migration (if not applied)")
{
    projectOption,
    migrationsOption,
    verboseOption
};

removeCommand.SetAction(
    (parseResult) =>
    {
        var projectPath = parseResult.GetValue(projectOption);
        var migrationsDir = parseResult.GetValue(migrationsOption)!;
        var verbose = parseResult.GetValue(verboseOption);

        try
        {
            var resolvedProject = ResolveProject(projectPath);
            var projectDir = Path.GetDirectoryName(resolvedProject)!;
            var fullMigrationsDir = Path.Combine(projectDir, migrationsDir);

            if (!Directory.Exists(fullMigrationsDir))
            {
                Console.WriteLine("No migrations directory found.");
                return;
            }

            // Find latest migration file by timestamp prefix
            var migrationFiles = Directory
                .GetFiles(fullMigrationsDir, "*.cs")
                .Where(f => !f.EndsWith(".Designer.cs") && !f.Contains("ModelSnapshot"))
                .OrderByDescending(f => Path.GetFileName(f))
                .ToList();

            if (migrationFiles.Count == 0)
            {
                Console.WriteLine("No migrations to remove.");
                return;
            }

            var lastMigration = migrationFiles[0];
            var lastMigrationName = Path.GetFileNameWithoutExtension(lastMigration);
            var designerFile = Path.Combine(fullMigrationsDir, $"{lastMigrationName}.Designer.cs");

            Console.WriteLine($"Removing migration: {lastMigrationName}");

            File.Delete(lastMigration);
            if (File.Exists(designerFile))
                File.Delete(designerFile);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Removed migration '{lastMigrationName}'.");
            Console.ResetColor();

            // Regenerate snapshot from previous migration if one exists
            if (migrationFiles.Count > 1)
            {
                Console.WriteLine(
                    "Note: Rebuild and re-run 'add' to regenerate the snapshot from the previous migration."
                );
            }
            else
            {
                // No more migrations, delete snapshot
                var snapshotFile = Directory
                    .GetFiles(fullMigrationsDir, "*ModelSnapshot.cs")
                    .FirstOrDefault();
                if (snapshotFile is not null)
                {
                    File.Delete(snapshotFile);
                    Console.WriteLine("Deleted model snapshot (no migrations remaining).");
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"Error: {ex.Message}");
            Console.ResetColor();
        }
    }
);

// ═══════════════════════════════════════════════
// Wire up & run
// ═══════════════════════════════════════════════
rootCommand.Add(addCommand);
rootCommand.Add(listCommand);
rootCommand.Add(removeCommand);

var config = new CommandLineConfiguration(rootCommand);
return await config.InvokeAsync(args);

// ═══════════════════════════════════════════════
// Helper methods
// ═══════════════════════════════════════════════

static string ResolveProject(string? projectPath)
{
    if (projectPath is not null)
    {
        if (!File.Exists(projectPath))
            throw new FileNotFoundException($"Project file not found: {projectPath}");
        return Path.GetFullPath(projectPath);
    }

    var csprojFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.csproj");
    return csprojFiles.Length switch
    {
        0
            => throw new InvalidOperationException(
                "No .csproj file found in current directory. Use --project to specify one."
            ),
        1 => csprojFiles[0],
        _
            => throw new InvalidOperationException(
                $"Multiple .csproj files found. Use --project to specify one: {string.Join(", ", csprojFiles.Select(Path.GetFileName))}"
            )
    };
}

static string BuildAndGetAssemblyPath(string projectPath, bool verbose)
{
    var startInfo = new ProcessStartInfo
    {
        FileName = "dotnet",
        Arguments = $"build \"{projectPath}\" -c Release --nologo -v q",
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };

    using var process = Process.Start(startInfo)!;
    var stdout = process.StandardOutput.ReadToEnd();
    var stderr = process.StandardError.ReadToEnd();
    process.WaitForExit();

    if (verbose && stdout.Length > 0)
        Console.WriteLine(stdout);

    if (process.ExitCode != 0)
        throw new InvalidOperationException($"Build failed:\n{stderr}\n{stdout}");

    // Determine output path
    var projectDir = Path.GetDirectoryName(projectPath)!;
    var projectName = Path.GetFileNameWithoutExtension(projectPath);

    // Try to find the DLL in standard locations
    var candidates = new[]
    {
        Path.Combine(projectDir, "bin", "Release", "net9.0", $"{projectName}.dll"),
        Path.Combine(projectDir, "bin", "Release", "net8.0", $"{projectName}.dll"),
        Path.Combine(projectDir, "bin", "Release", "net7.0", $"{projectName}.dll"),
        Path.Combine(projectDir, "bin", "Debug", "net9.0", $"{projectName}.dll"),
        Path.Combine(projectDir, "bin", "Debug", "net8.0", $"{projectName}.dll"),
    };

    var dllPath = candidates.FirstOrDefault(File.Exists);
    if (dllPath is null)
    {
        // Fallback: search recursively
        var found = Directory
            .GetFiles(
                Path.Combine(projectDir, "bin"),
                $"{projectName}.dll",
                SearchOption.AllDirectories
            )
            .OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc)
            .FirstOrDefault();
        if (found is null)
            throw new FileNotFoundException($"Could not find built assembly: {projectName}.dll");
        dllPath = found;
    }

    return dllPath;
}

static Assembly LoadAssembly(string assemblyPath)
{
    var loadContext = new System.Runtime.Loader.AssemblyLoadContext("MigrationDesign", true);

    // Add resolver for dependencies in the same directory
    var assemblyDir = Path.GetDirectoryName(assemblyPath)!;
    loadContext.Resolving += (context, name) =>
    {
        var candidatePath = Path.Combine(assemblyDir, $"{name.Name}.dll");
        if (File.Exists(candidatePath))
            return context.LoadFromAssemblyPath(candidatePath);
        return null;
    };

    return loadContext.LoadFromAssemblyPath(assemblyPath);
}

static IMongoSchemaModelProvider DiscoverModelProvider(Assembly assembly)
{
    var providerType = assembly
        .GetTypes()
        .FirstOrDefault(t =>
            typeof(IMongoSchemaModelProvider).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface
        );

    if (providerType is null)
        throw new InvalidOperationException(
            $"No type implementing {nameof(IMongoSchemaModelProvider)} found in assembly '{assembly.GetName().Name}'. "
                + "Create a class that implements IMongoSchemaModelProvider to define your desired schema."
        );

    return (IMongoSchemaModelProvider)Activator.CreateInstance(providerType)!;
}

static MongoModelSnapshot? DiscoverLastSnapshot(Assembly assembly)
{
    // Try to find snapshot type in the assembly
    var snapshotType = assembly
        .GetTypes()
        .FirstOrDefault(t => t.IsSubclassOf(typeof(MongoModelSnapshot)) && !t.IsAbstract);

    if (snapshotType is not null)
        return (MongoModelSnapshot)Activator.CreateInstance(snapshotType)!;

    return null;
}

static string? InferNamespace(string projectPath, string migrationsDir)
{
    var projectName = Path.GetFileNameWithoutExtension(projectPath);
    var cleanDir = migrationsDir.Replace('/', '.').Replace('\\', '.');
    return $"{projectName}.{cleanDir}";
}
