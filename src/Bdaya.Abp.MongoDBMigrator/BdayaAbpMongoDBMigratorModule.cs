namespace Bdaya.Abp.MongoDBMigrator;

using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

[DependsOn(typeof(AbpMongoDbModule))]
public class BdayaAbpMongoDBMigratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<IMongoDbMigrator, DefaultMongoDbMigrator>();
    }
}
