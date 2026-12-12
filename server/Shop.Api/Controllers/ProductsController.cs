// GET /api/products (API.md §1, D-63, D-76): כל המוצרים לדף הקטלוג, כרטיסים באותו מבנה של הצ'אט.
// Controller דק: קורא לשירות אחד ומחזיר.
using Microsoft.AspNetCore.Mvc;
using Shop.Services.Classes;
using Shop.Services.DTOs;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ProductCardBuilder _cardBuilder;

    public ProductsController(ProductCardBuilder cardBuilder)
    {
        _cardBuilder = cardBuilder;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync(CancellationToken ct)
    {
        List<ProductCardDto> cards = await _cardBuilder.BuildCatalogAsync(ct);
        return Ok(cards);
    }
}