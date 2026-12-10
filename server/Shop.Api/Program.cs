using Scalar.AspNetCore;
using Shop.Api.Handlers;
using Shop.Api.Middleware;
using Shop.Infrastructure.Data;
using Shop.Infrastructure.Extensions;
using Shop.Services.Classes;
using Shop.Services.Interfaces;
using Shop.Services.Tools;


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

// Errors as ProblemDetails (D-73)
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataLoader>();
    await seeder.RunAsync();
}

// Pipeline order matters (SPEC 4.7, CARD_1.4 4.1)
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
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
app.Run();