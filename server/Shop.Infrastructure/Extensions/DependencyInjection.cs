//בקובץ הזה מגדירים את ההזרקות

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Data;
using Shop.Services.Interfaces;
using Shop.Infrastructure.Repositories;
using Microsoft.Extensions.Options;
using Shop.Infrastructure.Clients;
using Shop.Infrastructure.Options;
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
        // ai-service settings through IOptions (D-77, D-110). Checked when the server starts
        services.AddOptions<AiServiceOptions>()
            .Bind(configuration.GetSection("AiService"))   // BaseUrl, TimeoutSeconds
            .Configure(options => options.InternalApiKey = configuration["INTERNAL_API_KEY"] ?? "")
            .Validate(options => !string.IsNullOrEmpty(options.BaseUrl),
                "AiService:BaseUrl is not configured.")
            .Validate(options => options.TimeoutSeconds > 0,
                "AiService:TimeoutSeconds must be a positive whole number.")
            .Validate(options => !string.IsNullOrEmpty(options.InternalApiKey),
                "INTERNAL_API_KEY is not configured.")
            .ValidateOnStart();

        // Typed HttpClient (D-77): the factory reuses connections, we only set address and timeout
        services.AddHttpClient<IAiServiceClient, AiServiceClient>((serviceProvider, client) =>
        {
            AiServiceOptions options = serviceProvider.GetRequiredService<IOptions<AiServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        return services;
    }

}