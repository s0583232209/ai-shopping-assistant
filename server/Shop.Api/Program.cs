// נקודת הכניסה של ה-server: רק חיווט (רישום שירותים וצינור הבקשה), בלי לוגיקה (D-67, D-71).
// בכל כרטיס נוספים כאן רישומים לפי SPEC §4.7.

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// OpenAPI נשאר בשביל Scalar בפיתוח (החלטת המשתמש, כרטיס 1.2)
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
