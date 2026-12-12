// מכין מסד בדיקות אמיתי ב-Postgres, פעם אחת לכל ההרצה (D-99). משותף לכל המחלקות דרך DatabaseCollection.
// מוחק את shop_test, יוצר אותו מחדש עם המיגרציות, וזורע קטלוג קטן שנבנה בשביל הבדיקות.
// מחרוזת החיבור מגיעה ממשתנה הסביבה TEST_CONNECTION_STRING, ולא מהקוד (אין סודות במאגר).
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.Domain.Entities;
using Shop.Infrastructure.Data;

namespace Shop.Infrastructure.Tests;

public class TestDatabaseFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "TEST_CONNECTION_STRING";

    // המסד נמחק בכל הרצה. כדי שלא יימחק בטעות מסד הפיתוח, מותר רק מסד בשם הזה
    private const string TestDatabaseName = "shop_test";

    private string _connectionString = "";

    // הישויות שנזרעו, עם המזהים שהמסד נתן להן. הבדיקות משוות אליהן
    public TestCatalog Catalog { get; } = new();

    public async Task InitializeAsync()
    {
        string? connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionStringVariable} to the '{TestDatabaseName}' database on the docker compose Postgres.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (builder.Database != TestDatabaseName)
        {
            throw new InvalidOperationException(
                $"{ConnectionStringVariable} must point to '{TestDatabaseName}', because the tests delete and recreate it.");
        }

        _connectionString = connectionString;

        await using AppDbContext db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        Catalog.AddTo(db);
        await db.SaveChangesAsync();
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connectionString, npgsql => npgsql.UseVector())
            .Options;
        return new AppDbContext(options);
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }
}
