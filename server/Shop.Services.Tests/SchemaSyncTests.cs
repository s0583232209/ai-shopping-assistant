// בדיקת הסנכרון של D-12: שמות השדות בסכמה שהמודל רואה זהים לשמות המאפיינים ב-record הקלט.
// זה השימוש היחיד ב-reflection בפרויקט, והוא רק בבדיקות (CARD_1.4 §4.7).
using System.Text.Json;
using Shop.Services.Classes;
using Shop.Services.Interfaces;
using Shop.Services.Tests.Fakes;
using Shop.Services.Tools;

namespace Shop.Services.Tests;

public class SchemaSyncTests
{
    // כל Tool אמיתי חייב להופיע כאן. Tool חדש = שורה חדשה ברשימה (CLAUDE.md, "Tool חדש")
    public static TheoryData<ITool> AllTools
    {
        get
        {
            var repository = new FakeCatalogRepository(LookupTestData.Create());
            var searchService = new ProductSearchService(repository, new CatalogValueResolver(repository),
                                                         new FakePriceCalculator());
            return new TheoryData<ITool>
            {
                new FakeTool(),
                new SearchProductsTool(searchService),
                new GetProductDetailsTool(repository, new FakePriceCalculator())
            };
        }
    }

    [Theory]
    [MemberData(nameof(AllTools))]
    public void SchemaProperties_MatchInputRecord(ITool tool)
    {
        var mismatches = FindMismatches(tool);

        Assert.True(mismatches.Count == 0, $"{tool.Name}: {string.Join(", ", mismatches)}");
    }

    [Fact]
    public void BrokenTool_MismatchIsDetected()
    {
        // מוודא שהבדיקה באמת נכשלת כשיש חוסר התאמה, ולא עוברת תמיד
        var mismatches = FindMismatches(new BrokenFakeTool());

        Assert.Equal(new[] { "extra (only in code)" }, mismatches);
    }

    private static List<string> FindMismatches(ITool tool)
    {
        // השמות בקוד: מאפייני ה-record, ב-camelCase כמו ב-JSON (Name -> name)
        var codeNames = new HashSet<string>();
        foreach (var property in tool.InputType.GetProperties())
        {
            codeNames.Add(char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1));
        }

        // השמות בסכמה: המפתחות של "properties" אחרי המרה ל-JSON
        var schemaNames = new HashSet<string>();
        JsonElement schema = JsonSerializer.SerializeToElement(tool.InputSchema);
        foreach (var property in schema.GetProperty("properties").EnumerateObject())
        {
            schemaNames.Add(property.Name);
        }

        var mismatches = new List<string>();
        foreach (var name in codeNames)
        {
            if (!schemaNames.Contains(name)) mismatches.Add($"{name} (only in code)");
        }
        foreach (var name in schemaNames)
        {
            if (!codeNames.Contains(name)) mismatches.Add($"{name} (only in schema)");
        }
        return mismatches;
    }
}
