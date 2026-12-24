using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/categories")]
public sealed class AdminCategoriesController(AdminService admin) : ControllerBase
{
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateCategory(SaveCategoryRequest request)
    {
        var (id, error) = await admin.CreateCategoryAsync(request);
        return error is null ? Ok(new { id }) : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, SaveCategoryRequest request)
    {
        var error = await admin.UpdateCategoryAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var error = await admin.DeleteCategoryAsync(id);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }
}
