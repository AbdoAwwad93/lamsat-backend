using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Services;
using LamsatBeauty.Api.Services.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _admin;
    private readonly AuthService _auth;
    private readonly MediaService _media;
    private readonly ICustomerMediaService _customerMedia;

    public AdminController(
        AdminService admin,
        AuthService auth,
        MediaService media,
        ICustomerMediaService customerMedia)
    {
        _admin = admin;
        _auth = auth;
        _media = media;
        _customerMedia = customerMedia;
    }

    [EnableRateLimiting("login")]
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);
        if (result.UpdateFailed)
            return Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "تعذر إكمال تسجيل الدخول.");

        return result.Tokens is null
            ? Unauthorized(new { message = "بيانات الدخول غلط." })
            : Ok(result.Tokens);
    }

    [HttpPost("auth/refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var result = await _auth.RefreshAsync(request);
        return result is null
            ? Unauthorized(new { message = "الجلسة انتهت، سجل دخول تاني." })
            : Ok(result);
    }

    [HttpPost("auth/logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await _auth.LogoutAsync(request);
        return NoContent();
    }

    [Authorize]
    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] OrderStatus? status) =>
        Ok(await _admin.GetOrdersAsync(status));

    [Authorize]
    [HttpGet("orders/{orderId:guid}/payment-receipt")]
    public async Task<IActionResult> PaymentReceipt(
        Guid orderId, CancellationToken cancellationToken)
    {
        var image = await _customerMedia.GetPaymentReceiptForAdminAsync(
            orderId, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpPatch("orders/{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, UpdateOrderStatusRequest request)
    {
        var error = await _admin.UpdateOrderStatusAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("orders/{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, RecordPaymentRequest request)
    {
        var error = await _admin.RecordPaymentAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("payments/{id:guid}/confirm")]
    public async Task<IActionResult> ConfirmPayment(Guid id)
    {
        var (found, error) = await _admin.ConfirmPaymentAsync(id);
        if (!found) return NotFound();
        return error is null ? NoContent() : Conflict(new { message = error });
    }

    [Authorize]
    [HttpGet("custom-requests")]
    public async Task<IActionResult> CustomRequests([FromQuery] CustomRequestStatus? status) =>
        Ok(await _admin.GetCustomRequestsAsync(status));

    [Authorize]
    [HttpGet("custom-requests/{id:guid}/reference-image")]
    public async Task<IActionResult> CustomReferenceImage(Guid id, CancellationToken cancellationToken)
    {
        var image = await _customerMedia.GetLegacyCustomReferenceForAdminAsync(id, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpGet("custom-requests/{id:guid}/reference-images/{imageId:guid}")]
    public async Task<IActionResult> CustomReferenceImage(
        Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var image = await _customerMedia.GetCustomReferenceForAdminAsync(
            id, imageId, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpGet("products")]
    public async Task<IActionResult> Products() => Ok(await _admin.GetProductsAsync());

    [Authorize]
    [HttpPost("custom-requests/{id:guid}/quote")]
    public async Task<IActionResult> QuoteCustomRequest(Guid id, QuoteCustomRequestRequest request)
    {
        var error = await _admin.QuoteCustomRequestAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPatch("custom-requests/{id:guid}/status")]
    public async Task<IActionResult> UpdateCustomRequestStatus(Guid id, UpdateCustomRequestStatusRequest request)
    {
        var error = await _admin.UpdateCustomRequestStatusAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("custom-requests/{id:guid}/convert")]
    public async Task<IActionResult> ConvertCustomRequest(Guid id)
    {
        var (orderNumber, error) = await _admin.ConvertCustomRequestAsync(id);
        return error is null ? Ok(new { orderNumber }) : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("products/{id:guid}/images")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> AddProductImage(
        Guid id, IFormFile file, [FromForm] string? altText, CancellationToken cancellationToken)
    {
        var (image, error) = await _media.AddProductImageAsync(id, file, altText, cancellationToken);
        return error is null
            ? Ok(new { image!.Id, image.Url, image.AltText, image.SortOrder })
            : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("products/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteProductImage(Guid imageId, CancellationToken cancellationToken) =>
        await _media.DeleteProductImageAsync(imageId, cancellationToken) ? NoContent() : NotFound();

    [Authorize]
    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(SaveCategoryRequest request)
    {
        var (id, error) = await _admin.CreateCategoryAsync(request);
        return error is null ? Ok(new { id }) : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, SaveCategoryRequest request)
    {
        var error = await _admin.UpdateCategoryAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var error = await _admin.DeleteCategoryAsync(id);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(SaveProductRequest request)
    {
        var (id, error) = await _admin.CreateProductAsync(request);
        return error is null ? Ok(new { id }) : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPut("products/{id:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid id, SaveProductRequest request)
    {
        var error = await _admin.UpdateProductAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("products/{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id) =>
        await _admin.DeleteProductAsync(id) ? NoContent() : NotFound();

    [Authorize]
    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(UpdateSettingsRequest request)
    {
        await _admin.UpdateSettingsAsync(request);
        return NoContent();
    }

    [Authorize]
    [HttpGet("settings")]
    public async Task<IActionResult> Settings() => Ok(await _admin.GetSettingsAsync());

    private IActionResult PrivateImage(StoredObject? image)
    {
        if (image is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        var contentType = image.ContentType is "image/jpeg" or "image/png" or "image/webp"
            ? image.ContentType
            : "application/octet-stream";
        return File(image.Content, contentType);
    }
}
