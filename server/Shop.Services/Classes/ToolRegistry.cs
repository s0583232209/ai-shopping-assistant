using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;
using System.Text.Json;
namespace Shop.Services.Classes;

public class ToolRegistry
{
    private readonly IEnumerable<ITool> _tools;
    public ToolRegistry(IEnumerable<ITool> tools)
    {
        _tools = tools;
    }
    public List<ToolSchemaDto> GetSchemas()
    {
        var schemas = new List<ToolSchemaDto>();
        foreach (var tool in _tools)
        {
            schemas.Add(new ToolSchemaDto(tool.Name, tool.Description, tool.InputSchema));
        }
        return schemas;
    }
    public bool Exists(string name)
    {
        foreach (var tool in _tools)
        {
            if (tool.Name == name) return true;
        }
        return false;
    }

    public async Task<object> ExecuteAsync(string name, JsonElement input, CancellationToken ct)
    {
        ITool? found = null;
        foreach (var tool in _tools)
        {
            if (tool.Name == name) found = tool;
        }
        if (found == null)
        {
            // The controller calls Exists first, so reaching here is a bug (500)
            throw new InvalidOperationException($"Tool '{name}' is not registered");
        }

        try
        {
            return await found.ExecuteAsync(input, ct);
        }
        catch (JsonException ex)
        {
            // Input did not match the tool's input record (e.g. "limit": "abc"): the model can fix it
            throw new ToolValidationException("INVALID_VALUE", $"Invalid input: {ex.Message}");
        }
    }
}