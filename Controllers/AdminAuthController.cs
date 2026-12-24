using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/auth")]
public sealed class AdminAuthController(AuthService auth) : ControllerBase
{
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await auth.LoginAsync(request);
        if (result.UpdateFailed)
            return Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "تعذر إكمال تسجيل الدخول.");

        return result.Tokens is null
            ? Unauthorized(new { message = "بيانات الدخول غلط." })
            : Ok(result.Tokens);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var result = await auth.RefreshAsync(request);
        return result is null
            ? Unauthorized(new { message = "الجلسة انتهت، سجل دخول تاني." })
            : Ok(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await auth.LogoutAsync(request);
        return NoContent();
    }
}
