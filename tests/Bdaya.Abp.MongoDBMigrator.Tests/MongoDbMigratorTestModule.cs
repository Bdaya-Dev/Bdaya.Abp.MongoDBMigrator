using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Volo.Abp.Authorization;
using Volo.Abp.Autofac;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;
using Bdaya.Abp.MongoDBMigrator.Tests.Contexts;

namespace Bdaya.Abp.MongoDBMigrator.Tests;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(AbpAuthorizationModule),
    typeof(BdayaAbpMongoDBMigratorModule)
)]
public class MongoDbMigratorTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = MongoDbMigratorTestModule.TestConnectionString
            ?? throw new InvalidOperationException("TestConnectionString must be set before configuring the module.");

        var urlBuilder = new MongoUrlBuilder(connectionString)
        {
            DatabaseName = "Db_" + Guid.NewGuid().ToString("N"),
            AuthenticationSource = "admin"
        };
        var connStr = urlBuilder.ToString();

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connStr;
        });
        context.Services.AddAlwaysAllowAuthorization();
        context.Services.AddMongoDbContext<TestMongoDbContext1>(options =>
        {
            options.AddDefaultRepositories<ITestMongoDbContext1>();
        });
        context.Services.AddMongoDbContext<TestMongoDbContext2>(options =>
        {
            options.AddDefaultRepositories<ITestMongoDbContext2>();
        });
    }

    /// <summary>
    /// Set by the test fixture before ABP module initialization.
    /// </summary>
    internal static string? TestConnectionString { get; set; }
}
