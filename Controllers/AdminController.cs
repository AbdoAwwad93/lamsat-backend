using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public AdminController(AppDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);
        return result is null
            ? Unauthorized(new { message = "بيانات الدخول غلط." })
            : Ok(result);
    }

    [Authorize]
    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] OrderStatus? status) =>
        Ok(await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Payments)
            .Where(o => status == null || o.Status == status)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id, o.OrderNumber, o.Type, o.Status, o.ItemDescription, o.ChosenColor,
                o.TotalPrice, o.DepositAmount, o.DeliveryFee, o.RemainingAmount,
                CustomerName = o.Customer!.Name, CustomerPhone = o.Customer.Phone,
                o.DeliveryCity, o.DeliveryAddress, o.CustomerNotes, o.AdminNotes,
                o.CreatedAt, o.DepositConfirmedAt,
                Payments = o.Payments.OrderBy(p => p.CreatedAt).Select(p => new
                {
                    p.Id, p.Kind, p.Method, p.Status, p.Amount, p.Reference, p.CreatedAt, p.ConfirmedAt
                })
            })
            .ToListAsync());

    [Authorize]
    [HttpPatch("orders/{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] OrderStatus status)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        if (status == OrderStatus.Delivered) order.DeliveredAt = DateTime.UtcNow;
        if (status == OrderStatus.Cancelled) order.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("custom-requests")]
    public async Task<IActionResult> CustomRequests([FromQuery] CustomRequestStatus? status) =>
        Ok(await _db.CustomRequests
            .Include(r => r.Customer)
            .Where(r => status == null || r.Status == status)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id, r.Status, r.PieceType, r.Description, r.Colors, r.ColorNote, r.Size,
                r.Handle, r.Lining, r.Zipper, r.Notes, r.ReferenceImageUrl,
                r.QuotedPrice, r.QuotedDepositAmount, r.QuotedProductionTime, r.AdminNotes,
                CustomerName = r.Customer!.Name, CustomerPhone = r.Customer.Phone,
                r.CreatedAt
            })
            .ToListAsync());

    [Authorize]
    [HttpGet("products")]
    public async Task<IActionResult> Products() =>
        Ok(await _db.Products.Include(p => p.Category).Include(p => p.Images)
            .OrderBy(p => p.SortOrder).ThenByDescending(p => p.CreatedAt).ToListAsync());

    [Authorize]
    [HttpGet("settings")]
    public async Task<IActionResult> Settings() =>
        Ok(await _db.StoreSettings.FirstOrDefaultAsync() ?? new StoreSettings());
}
