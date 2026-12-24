using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/settings")]
public sealed class AdminSettingsController(AdminService admin) : ControllerBase
{
    [Authorize]
    [HttpPut]
    public async Task<IActionResult> UpdateSettings(UpdateSettingsRequest request)
    {
        await admin.UpdateSettingsAsync(request);
        return NoContent();
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Settings() => Ok(await admin.GetSettingsAsync());
}
