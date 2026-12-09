
using Microsoft.AspNetCore.Mvc;
using Shop.Services.DTOs;
namespace Shop.Api.Controllers;

using Shop.Services.Classes;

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
    //[HttpGet("facets")]
    //public FacetsDto GetFacetsAsync()
    //{
    //    // Simulate an asynchronous operation
    //    await Task.Delay(100);
    //    return Ok(new { message = "Tools - GetFacetsAsync endpoint is working!" });
    //}
    //[HttpGet("execute")]
    //public IActionResult ExecuteAsync()
    //{
    //    // Simulate an asynchronous operation
    //    await Task.Delay(100);
    //    return Ok(new { message = "Tools - ExecuteAsync endpoint is working!" });


}

