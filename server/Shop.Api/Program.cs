using Scalar.AspNetCore;
using Shop.Api.Extensions;
using Shop.Api.Middleware;
using Shop.Infrastructure.Data;
using Shop.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// All DI registration lives outside this file (D-147):
// AddApi: ASP.NET itself (controllers, errors, CORS, forwarded headers, rate limit)
// AddInfrastructure: database, repositories, external clients, and the Services layer
builder.Services.AddApi(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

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
