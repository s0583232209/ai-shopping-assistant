
using Microsoft.AspNetCore.Mvc;
namespace Shop.Api.Controllers;

using Shop.Services.Classes;

[ApiController]
[Route("tools")]
public class ToolsController : ControllerBase
{
    private readonly ToolRegistry _registry;
    public ToolsController(ToolRegistry registry)
    {
        _registry = registry;
    }
    [HttpGet("schema")]
    public IActionResult GetSchema()
    {
        return Ok(new { tools = _registry.GetSchemas() });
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

