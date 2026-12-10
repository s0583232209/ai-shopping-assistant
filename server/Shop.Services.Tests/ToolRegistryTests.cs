// בדיקות ל-ToolRegistry: איסוף הסכמות, זיהוי שם, הרצה, ותרגום קלט שבור ל-400 (CARD_1.4 §4.2, §4.4).
using System.Text.Json;
using Shop.Services.Classes;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class ToolRegistryTests
{
    private readonly ToolRegistry _registry = new ToolRegistry(new[] { new FakeTool() });

    [Fact]
    public void GetSchemas_ReturnsNameDescriptionAndSchemaOfEachTool()
    {
        var schemas = _registry.GetSchemas();

        Assert.Single(schemas);
        Assert.Equal("fake_tool", schemas[0].Name);
        Assert.Equal("A tool used only in tests.", schemas[0].Description);
        Assert.NotNull(schemas[0].InputSchema);
    }

    [Fact]
    public void GetSchemas_NoTools_ReturnsEmptyList()
    {
        var registry = new ToolRegistry(new List<Shop.Services.Interfaces.ITool>());

        Assert.Empty(registry.GetSchemas());
    }

    [Fact]
    public void Exists_KnownName_True_UnknownName_False()
    {
        Assert.True(_registry.Exists("fake_tool"));
        Assert.False(_registry.Exists("no_such_tool"));
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_ReturnsToolResult()
    {
        var input = JsonDocument.Parse("""{ "name": "abc", "count": 2 }""").RootElement;

        object result = await _registry.ExecuteAsync("fake_tool", input, CancellationToken.None);

        Assert.Equal("""{"echo":"abc"}""", JsonSerializer.Serialize(result));
    }

    [Fact]
    public async Task ExecuteAsync_WrongInputType_ThrowsInvalidValue()
    {
        // count צריך להיות מספר, ונשלח בוליאני: המודל יכול לתקן את זה, ולכן 400 ולא 500
        var input = JsonDocument.Parse("""{ "name": "abc", "count": true }""").RootElement;

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => _registry.ExecuteAsync("fake_tool", input, CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownName_ThrowsInvalidOperation()
    {
        // ה-Controller בודק Exists קודם, ולכן הגעה לכאן היא באג (500)
        var input = JsonDocument.Parse("{}").RootElement;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _registry.ExecuteAsync("no_such_tool", input, CancellationToken.None));
    }
}
