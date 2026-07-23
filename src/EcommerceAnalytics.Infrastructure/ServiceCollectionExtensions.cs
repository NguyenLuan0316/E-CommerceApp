using EcommerceAnalytics.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EcommerceAnalytics.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEcommerceInfrastructure(this IServiceCollection services, AppPaths? paths = null)
    {
        paths ??= AppPaths.CreateDefault();
        paths.EnsureDirectories();
        services.AddSingleton(paths);
        services.AddPooledDbContextFactory<AppDbContext>(options => options.UseSqlite($"Data Source={paths.DatabasePath}"));
        services.AddSingleton<IWorkbookAnalyzer, ClosedXmlWorkbookAnalyzer>();
        services.AddSingleton<IImportProcessor, ImportProcessor>();
        services.AddSingleton<IProductCatalogImporter, ProductCatalogImporter>();
        services.AddSingleton<IAnalyticsQueries, AnalyticsQueries>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        return services;
    }
}
