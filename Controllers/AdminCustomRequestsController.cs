using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

[ApiController]
[Route("api/admin/custom-requests")]
public sealed class AdminCustomRequestsController(
    AdminService admin,
    ICustomerMediaService customerMedia) : AdminControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> CustomRequests([FromQuery] CustomRequestStatus? status) =>
        Ok(await admin.GetCustomRequestsAsync(status));

    [Authorize]
    [HttpGet("{id:guid}/reference-image")]
    public async Task<IActionResult> LegacyReferenceImage(Guid id, CancellationToken cancellationToken)
    {
        var image = await customerMedia.GetLegacyCustomReferenceForAdminAsync(id, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpGet("{id:guid}/reference-images/{imageId:guid}")]
    public async Task<IActionResult> ReferenceImage(
        Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var image = await customerMedia.GetCustomReferenceForAdminAsync(
            id, imageId, cancellationToken);
        return PrivateImage(image);
    }

    [Authorize]
    [HttpPost("{id:guid}/quote")]
    public async Task<IActionResult> QuoteCustomRequest(Guid id, QuoteCustomRequestRequest request)
    {
        var error = await admin.QuoteCustomRequestAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateCustomRequestStatus(
        Guid id, UpdateCustomRequestStatusRequest request)
    {
        var error = await admin.UpdateCustomRequestStatusAsync(id, request);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    [Authorize]
    [HttpPost("{id:guid}/convert")]
    public async Task<IActionResult> ConvertCustomRequest(Guid id)
    {
        var (orderNumber, error) = await admin.ConvertCustomRequestAsync(id);
        return error is null ? Ok(new { orderNumber }) : BadRequest(new { message = error });
    }
}
