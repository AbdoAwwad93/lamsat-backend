using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api")]
public class PublicController : ControllerBase
{
    private readonly CatalogService _catalog;
    private readonly OrderService _orders;

    public PublicController(CatalogService catalog, OrderService orders)
    {
        _catalog = catalog;
        _orders = orders;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories() => Ok(await _catalog.GetCategoriesAsync());

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery] string? category, [FromQuery] string? search) =>
        Ok(await _catalog.GetProductsAsync(category, search));

    [HttpGet("products/{slug}")]
    public async Task<IActionResult> Product(string slug)
    {
        var product = await _catalog.GetProductAsync(slug);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> Settings() => Ok(await _catalog.GetSettingsAsync());

    [EnableRateLimiting("public-write")]
    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest request)
    {
        if (!OrderService.IsValidEgyptianMobile(request.CustomerPhone))
            return BadRequest(new { message = "رقم الموبايل مش صحيح." });
        var order = await _orders.CreateCatalogOrderAsync(request);
        return order is null
            ? BadRequest(new { message = "التصميم ده مش متاح للطلب دلوقتي." })
            : Ok(order);
    }

    [EnableRateLimiting("public-write")]
    [HttpPost("custom-requests")]
    public async Task<IActionResult> CreateCustomRequest(CreateCustomRequestRequest request)
    {
        if (!OrderService.IsValidEgyptianMobile(request.CustomerPhone))
            return BadRequest(new { message = "رقم الموبايل مش صحيح." });
        var id = await _orders.CreateCustomRequestAsync(request);
        return Ok(new { id, message = "وصلنا طلبك، هنكلمك على واتساب قريب." });
    }
}
