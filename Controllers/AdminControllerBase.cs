using LamsatBeauty.Api.Services.Storage;
using Microsoft.AspNetCore.Mvc;

namespace LamsatBeauty.Api.Controllers;

public abstract class AdminControllerBase : ControllerBase
{
    protected IActionResult PrivateImage(StoredObject? image)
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
