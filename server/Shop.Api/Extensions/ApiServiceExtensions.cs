// רישום ב-DI של מה ששייך ל-ASP.NET עצמו: Controllers, שגיאות, CORS, ה-IP האמיתי והגבלת הקצב.
// נמצא ב-Shop.Api, כי רק הפרויקט הזה מכיר את ASP.NET Core ואת GlobalExceptionHandler (D-147)

using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Api.Handlers;
using Shop.Services.Classes;

namespace Shop.Api.Extensions;

public static class ApiServiceExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddOpenApi();

        // Errors as ProblemDetails (D-73)
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        // CORS (D-106): only the Angular origin may call the server from a browser
        string? allowedOrigin = configuration["Cors:AllowedOrigin"];
        if (string.IsNullOrEmpty(allowedOrigin))
        {
            throw new InvalidOperationException("Cors:AllowedOrigin is not configured.");
        }

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy => policy
                .WithOrigins(allowedOrigin)
                .WithMethods("GET", "POST")
                .WithHeaders("Content-Type", "X-Request-Id"));
        });

        // The real client IP behind Cloud Run (D-139). Google's proxy appends the client IP to the end of
        // X-Forwarded-For. ForwardLimit = 1 (the default) takes only that last value, so a fake value sent
        // by the client is ignored. The proxy address is not known in advance, so the known lists are cleared
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        // Rate limit on /api/chat (D-20): fixed window, a counter per IP, in memory (per instance)
        int permitPerMinute = configuration.GetValue("RateLimit:PermitPerMinute", 20);
        if (permitPerMinute <= 0)
        {
            throw new InvalidOperationException("RateLimit:PermitPerMinute must be positive.");
        }

        services.AddRateLimiter(options =>
        {
            options.AddPolicy("chat", httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0   // over the limit: reject at once, do not wait in a queue
                }));

            // Over the limit: 429 in the same ProblemDetails format as every other error (D-73)
            options.OnRejected = async (context, ct) =>
            {
                HttpContext http = context.HttpContext;
                ILogger logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RateLimiting");
                logger.LogWarning("Rate limit exceeded for {ClientIp}", http.Connection.RemoteIpAddress);

                var problem = new ProblemDetails { Status = 429, Title = "Too Many Requests" };
                problem.Extensions["error"] = "RATE_LIMITED";
                problem.Extensions["message"] = ErrorMessages.RateLimited;

                http.Response.StatusCode = 429;
                await http.Response.WriteAsJsonAsync(problem, ct);
            };
        });

        return services;
    }
}
