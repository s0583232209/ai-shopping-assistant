// נקודת הכניסה של ה-server: רק חיווט (רישום שירותים וצינור הבקשה), בלי לוגיקה (D-67, D-71).
// בכל כרטיס נוספים כאן רישומים לפי SPEC §4.7.
using Scalar.AspNetCore;
using Shop.Infrastructure.Extensions;
using Shop.Infrastructure.Data;
using Shop.Services.Classes;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
// OpenAPI נשאר בשביל Scalar בפיתוח (החלטת המשתמש, כרטיס 1.2)
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ToolRegistry>();
builder.Services.AddScoped<FacetsService>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataLoader>();
    await seeder.RunAsync();
}
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); 
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
