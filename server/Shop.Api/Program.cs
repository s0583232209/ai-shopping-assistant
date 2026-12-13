using Scalar.AspNetCore;
using Shop.Api.Handlers;
using Shop.Api.Middleware;
using Shop.Infrastructure.Data;
using Shop.Infrastructure.Extensions;
using Shop.Services.Classes;
using Shop.Services.Interfaces;
using Shop.Services.Tools;
using Shop.Services.Options;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

// Services layer (D-77)
builder.Services.AddScoped<CatalogValueResolver>();
builder.Services.AddScoped<FacetsService>();
builder.Services.AddScoped<ToolRegistry>();
builder.Services.AddSingleton<IPriceCalculator, PriceCalculator>();
builder.Services.AddScoped<ProductSearchService>();
builder.Services.AddScoped<ITool, SearchProductsTool>();
builder.Services.AddScoped<ITool, GetProductDetailsTool>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<AlternativesFinder>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddSingleton<ImageSelector>();
builder.Services.AddScoped<ProductCardBuilder>(); builder.Services.AddOptions<ChatOptions>()
    .Bind(builder.Configuration.GetSection("Chat"))   // HistoryLimit, MaxMessageLength (env Chat__...)
    .Validate(options => options.HistoryLimit > 0 && options.HistoryLimit % 2 == 0,
        "Chat:HistoryLimit must be a positive even number.")
    .Validate(options => options.MaxMessageLength > 0,
        "Chat:MaxMessageLength must be positive.")
    .ValidateOnStart();
// Chat settings through IOptions (D-77). Checked when the server starts
builder.Services.AddOptions<ChatOptions>()  
    .Bind(builder.Configuration.GetSection("Chat"))   // HistoryLimit (env Chat__HistoryLimit)
    .Validate(options => options.HistoryLimit > 0 && options.HistoryLimit % 2 == 0,
        "Chat:HistoryLimit must be a positive even number.")
    .ValidateOnStart();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
// CORS (D-106): only the Angular origin may call the server from a browser
string? allowedOrigin = builder.Configuration["Cors:AllowedOrigin"];
if (string.IsNullOrEmpty(allowedOrigin))
{
    throw new InvalidOperationException("Cors:AllowedOrigin is not configured.");
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigin)
        .WithMethods("GET", "POST")
        .WithHeaders("Content-Type", "X-Request-Id"));
});
// The real client IP behind Cloud Run (D-139). Google's proxy appends the client IP to the end of
// X-Forwarded-For. ForwardLimit = 1 (the default) takes only that last value, so a fake value sent
// by the client is ignored. The proxy address is not known in advance, so the known lists are cleared
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Rate limit on /api/chat (D-20): fixed window, a counter per IP, in memory (per instance)
int permitPerMinute = builder.Configuration.GetValue("RateLimit:PermitPerMinute", 20);
if (permitPerMinute <= 0)
{
    throw new InvalidOperationException("RateLimit:PermitPerMinute must be positive.");
}
builder.Services.AddRateLimiter(options =>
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
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataLoader>();
    await seeder.RunAsync();
}

// Pipeline order matters (SPEC 4.7, CARD_1.4 4.1)
app.UseForwardedHeaders();   // first: everything after it sees the real client IP
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseCors();               // before the limiter, so a 429 also has CORS headers and the client can read it
app.UseRateLimiter();
app.UseMiddleware<InternalKeyMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "v1");
});
     app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health"); // 200 Healthy, 503 Unhealthy (D-134)
app.Run();