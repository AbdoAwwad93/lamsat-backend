using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/payments")]
public sealed class AdminPaymentsController(AdminService admin) : ControllerBase
{
    [Authorize]
    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> ConfirmPayment(Guid id)
    {
        var (found, error) = await admin.ConfirmPaymentAsync(id);
        if (!found) return NotFound();
        return error is null ? NoContent() : Conflict(new { message = error });
    }
}
