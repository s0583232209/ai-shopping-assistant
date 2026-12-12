using Scalar.AspNetCore;
using Shop.Api.Handlers;
using Shop.Api.Middleware;
using Shop.Infrastructure.Data;
using Shop.Infrastructure.Extensions;
using Shop.Services.Classes;
using Shop.Services.Interfaces;
using Shop.Services.Tools;
using Shop.Services.Options;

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
builder.Services.AddScoped<ProductCardBuilder>();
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
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataLoader>();
    await seeder.RunAsync();
}

// Pipeline order matters (SPEC 4.7, CARD_1.4 4.1)
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseCors();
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