// הנתיבים שה-ai-service קורא להם: סכמות ה-Tools, הערכים החוקיים, והרצת Tool (D-12, D-09, D-33).
// Controller דק: מקבל, קורא לשירות, מחזיר. שגיאות עולות ל-GlobalExceptionHandler (D-73).
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Shop.Services.Classes;
using Shop.Services.DTOs;

namespace Shop.Api.Controllers;

[ApiController]
[Route("tools")]
public class ToolsController : ControllerBase
{
    private readonly ToolRegistry _registry;
    private readonly FacetsService _facets;

    public ToolsController(ToolRegistry registry, FacetsService fs)
    {
        _registry = registry;
        _facets = fs;
    }

    [HttpGet("schema")]
    public IActionResult GetSchema()
    {
        return Ok(new { tools = _registry.GetSchemas() });
    }

    [HttpGet("facets")]
    public async Task<IActionResult> GetFacetsAsync(CancellationToken ct)
    {
        FacetsDto facets = await _facets.GetAsync(ct);
        return Ok(facets);
    }

    // POST /tools/{name}: runs one tool. Unknown name -> 404 (ai-service treats it as a system failure)
    [HttpPost("{name}")]
    public async Task<IActionResult> ExecuteAsync(string name, [FromBody] JsonElement input, CancellationToken ct)
    {
        if (!_registry.Exists(name))
        {
            return NotFound();
        }
        object result = await _registry.ExecuteAsync(name, input, ct);
        return Ok(result);
    }
}
