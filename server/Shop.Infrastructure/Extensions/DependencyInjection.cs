//בקובץ הזה מגדירים את ההזרקות

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Data;
using Shop.Services.Interfaces;
using Shop.Infrastructure.Repositories;
namespace Shop.Infrastructure.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {

        string ? connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Connection string 'Default' not found or is empty.");
        }
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString,
            npgsql => npgsql.UseVector()).EnableSensitiveDataLogging());
        services.AddScoped<SeedDataLoader>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ISettingsRepository, SettingsRepository>();
        return services;
    }

}