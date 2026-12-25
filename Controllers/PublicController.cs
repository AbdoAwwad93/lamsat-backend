using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api")]
public class PublicController : ControllerBase
{
    private readonly CatalogService _catalog;
    private readonly OrderService _orders;
    private readonly ICustomerMediaService _customerMedia;
    private readonly ICustomerUploadTokenService _uploadTokens;

    public PublicController(
        CatalogService catalog, OrderService orders, ICustomerMediaService customerMedia,
        ICustomerUploadTokenService uploadTokens)
    {
        _catalog = catalog;
        _orders = orders;
        _customerMedia = customerMedia;
        _uploadTokens = uploadTokens;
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
        if (!_orders.IsValidEgyptianMobile(request.CustomerPhone))
            return BadRequest(new { message = "رقم الموبايل مش صحيح." });
        var (order, error) = await _orders.CreateCatalogOrderAsync(request);
        return order is null
            ? BadRequest(new { message = error ?? "التصميم ده مش متاح للطلب دلوقتي." })
            : Ok(order);
    }

    // Payment invoice for one order. The upload token issued at order
    // creation is the customer's key; orders are never exposed by id alone.
    [AllowAnonymous]
    [HttpGet("orders/{id:guid}/invoice")]
    public async Task<IActionResult> OrderInvoice(
        Guid id,
        [FromHeader(Name = "X-Customer-Upload-Token")] string? uploadToken)
    {
        if (!_uploadTokens.TryValidate(
                uploadToken, CustomerUploadPurpose.OrderPaymentReceipt, out var orderId) ||
            orderId != id)
            return Unauthorized(new { message = "رابط الفاتورة مش صحيح أو انتهت صلاحيته." });
        var invoice = await _orders.GetInvoiceAsync(id);
        return invoice is null
            ? NotFound(new { message = "الطلب مش موجود." })
            : Ok(invoice);
    }

    [EnableRateLimiting("public-write")]
    [HttpPost("custom-requests")]
    public async Task<IActionResult> CreateCustomRequest(CreateCustomRequestRequest request)
    {
        if (!_orders.IsValidEgyptianMobile(request.CustomerPhone))
            return BadRequest(new { message = "رقم الموبايل مش صحيح." });
        var created = await _orders.CreateCustomRequestAsync(request);
        return Ok(new
        {
            created.Id,
            created.UploadToken,
            message = "وصلنا طلبك، هنكلمك على واتساب قريب."
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("public-write")]
    [HttpPost("custom-requests/{id:guid}/reference-images")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadCustomReference(
        Guid id,
        IFormFile file,
        [FromHeader(Name = "X-Customer-Upload-Token")] string? uploadToken,
        CancellationToken cancellationToken)
    {
        var result = await _customerMedia.UploadCustomReferenceAsync(
            id, uploadToken, file, cancellationToken);
        return result.Failure is null
            ? Ok(new { imageId = result.ResourceId, message = "تم رفع صورة التصميم بنجاح." })
            : UploadFailure(result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("public-write")]
    [HttpPost("payment-receipt")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadPaymentReceipt(
        IFormFile file,
        [FromHeader(Name = "X-Customer-Upload-Token")] string? uploadToken,
        CancellationToken cancellationToken)
    {
        var result = await _customerMedia.UploadPaymentReceiptAsync(
            uploadToken, file, cancellationToken);
        return result.Failure is null
            ? Ok(new { receiptId = result.ResourceId, message = "تم رفع إيصال الدفع للمراجعة." })
            : UploadFailure(result);
    }

    private IActionResult UploadFailure(CustomerUploadResult result) =>
        result.Failure switch
        {
            CustomerUploadFailure.InvalidToken => Unauthorized(new { message = result.Message }),
            CustomerUploadFailure.NotFound => NotFound(new { message = result.Message }),
            CustomerUploadFailure.InvalidImage => BadRequest(new { message = result.Message }),
            CustomerUploadFailure.Conflict => Conflict(new { message = result.Message }),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
}
