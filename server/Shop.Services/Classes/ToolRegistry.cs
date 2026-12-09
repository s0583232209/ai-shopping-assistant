using Shop.Services.Interfaces;
using Shop.Services.DTOs;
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
}