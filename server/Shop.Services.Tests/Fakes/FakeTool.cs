// Tools מזויפים לבדיקות של ToolRegistry ושל סנכרון הסכמות (D-12).
// FakeTool תקין. BrokenFakeTool שבור בכוונה: יש ב-record שדה שאין בסכמה.
using System.Text.Json;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public record FakeToolInput(string Name, int Count);

public class FakeTool : ITool
{
    public string Name => "fake_tool";
    public string Description => "A tool used only in tests.";

    public object InputSchema => new
    {
        type = "object",
        properties = new
        {
            name = new { type = "string" },
            count = new { type = "integer" }
        }
    };

    public Type InputType => typeof(FakeToolInput);

    public Task<object> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        // אותו דפוס שה-Tools האמיתיים ישתמשו בו בכרטיס 1.5: פענוח הקלט ל-record של ה-Tool.
        // קלט בטיפוס לא נכון זורק JsonException, ו-ToolRegistry מתרגם אותה ל-400.
        var request = input.Deserialize<FakeToolInput>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        object result = new { echo = request!.Name };
        return Task.FromResult(result);
    }
}

public record BrokenFakeToolInput(string Name, int Extra);

public class BrokenFakeTool : ITool
{
    public string Name => "broken_tool";
    public string Description => "Schema and input record do not match.";

    // חסר כאן "extra", בכוונה
    public object InputSchema => new
    {
        type = "object",
        properties = new
        {
            name = new { type = "string" }
        }
    };

    public Type InputType => typeof(BrokenFakeToolInput);

    public Task<object> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        return Task.FromResult<object>(new { });
    }
}
