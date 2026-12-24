using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/products")]
public sealed class AdminProductsController(AdminService admin, MediaService media) : ControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Products() => Ok(await admin.GetProductsAsync());

    [Authorize]
    [HttpPost("{id:guid}/images")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> AddProductImage(
        Guid id, IFormFile file, [FromForm] string? altText, CancellationToken cancellationToken)
    {
        var (image, error) = await media.AddProductImageAsync(id, file, altText, cancellationToken);
        return error is null
            ? Ok(new { image!.Id, image.Url, image.AltText, image.SortOrder })
            : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("images/{imageId:guid}")]
    public async Task<IActionResult> DeleteProductImage(Guid imageId, CancellationToken cancellationToken) =>
        await media.DeleteProductImageAsync(imageId, cancellationToken) ? NoContent() : NotFound();

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateProduct(SaveProductRequest request)
    {
        var (id, error) = await admin.CreateProductAsync(request);
        return error is null ? Ok(new { id }) : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid id, SaveProductRequest request)
    {
        var error = await admin.UpdateProductAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id) =>
        await admin.DeleteProductAsync(id) ? NoContent() : NotFound();
}
