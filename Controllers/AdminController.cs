using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _admin;
    private readonly AuthService _auth;

    public AdminController(AdminService admin, AuthService auth)
    {
        _admin = admin;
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
        Ok(await _admin.GetOrdersAsync(status));

    [Authorize]
    [HttpPatch("orders/{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] OrderStatus status) =>
        await _admin.UpdateOrderStatusAsync(id, status) ? NoContent() : NotFound();

    [Authorize]
    [HttpGet("custom-requests")]
    public async Task<IActionResult> CustomRequests([FromQuery] CustomRequestStatus? status) =>
        Ok(await _admin.GetCustomRequestsAsync(status));

    [Authorize]
    [HttpGet("products")]
    public async Task<IActionResult> Products() => Ok(await _admin.GetProductsAsync());

    [Authorize]
    [HttpGet("settings")]
    public async Task<IActionResult> Settings() => Ok(await _admin.GetSettingsAsync());
}
