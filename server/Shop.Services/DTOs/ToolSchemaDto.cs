using System.Text.Json.Serialization;
namespace Shop.Services.DTOs;

public record ToolSchemaDto(
    string Name,
    string Description,
    [property: JsonPropertyName("input_schema")] object InputSchema);

