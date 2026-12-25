using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/orders")]
public sealed class AdminOrdersController(
    AdminService admin,
    OrderService orders,
    ICustomerMediaService customerMedia) : AdminControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Orders([FromQuery] OrderStatus? status) =>
        Ok(await admin.GetOrdersAsync(status));

    [Authorize]
    [HttpGet("{id:guid}/invoice")]
    public async Task<IActionResult> Invoice(Guid id)
    {
        var invoice = await orders.GetInvoiceAsync(id);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [Authorize]
    [HttpGet("{orderId:guid}/payment-receipt")]
    public async Task<IActionResult> PaymentReceipt(Guid orderId, CancellationToken cancellationToken)
    {
        var image = await customerMedia.GetPaymentReceiptForAdminAsync(orderId, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, UpdateOrderStatusRequest request)
    {
        var error = await admin.UpdateOrderStatusAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, RecordPaymentRequest request)
    {
        var error = await admin.RecordPaymentAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }
}
