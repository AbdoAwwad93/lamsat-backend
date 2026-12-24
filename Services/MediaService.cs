using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

// Local disk storage for now (wwwroot/uploads). Swap the save/delete internals
// for Cloudinary/R2 later without touching controllers.
public class MediaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxBytes = 5 * 1024 * 1024;

    public MediaService(IUnitOfWork unitOfWork, IWebHostEnvironment env, IConfiguration config)
    {
        _unitOfWork = unitOfWork;
        _env = env;
        _config = config;
    }

    public async Task<(ProductImage? Image, string? Error)> AddProductImageAsync(
        Guid productId, IFormFile file, string? altText)
    {
        var product = await _unitOfWork.Media.GetProductAsync(productId);
        if (product is null) return (null, "المنتج مش موجود.");
        var (url, publicId, error) = await SaveAsync(file, "products");
        if (error is not null) return (null, error);

        var sortOrder = await _unitOfWork.Media.GetProductImageCountAsync(productId);
        var image = new ProductImage
        {
            ProductId = productId, Url = url!, PublicId = publicId,
            AltText = altText, SortOrder = sortOrder
        };
        _unitOfWork.Media.AddProductImage(image);
        await _unitOfWork.Media.SaveChangesAsync();
        return (image, null);
    }

    public async Task<bool> DeleteProductImageAsync(Guid imageId)
    {
        var image = await _unitOfWork.Media.GetProductImageAsync(imageId);
        if (image is null) return false;
        DeleteFile(image.PublicId);
        _unitOfWork.Media.RemoveProductImage(image);
        await _unitOfWork.Media.SaveChangesAsync();
        return true;
    }

    public async Task<(string? Url, string? PublicId, string? Error)> SaveAsync(IFormFile file, string folder)
    {
        if (file.Length == 0) return (null, null, "الملف فاضي.");
        if (file.Length > MaxBytes) return (null, null, "الصورة أكبر من ٥ ميجا.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return (null, null, "الصيغ المسموحة JPG وPNG وWebP بس.");
        if (!await HasValidImageSignatureAsync(file, extension))
            return (null, null, "الملف ده مش صورة صحيحة.");

        var relative = $"uploads/{folder}/{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), relative);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using (var stream = File.Create(fullPath))
            await file.CopyToAsync(stream);

        var baseUrl = (_config["Storage:PublicBaseUrl"] ?? string.Empty).TrimEnd('/');
        var url = string.IsNullOrEmpty(baseUrl) ? $"/{relative}" : $"{baseUrl}/{relative}";
        return (url, relative, null);
    }

    private void DeleteFile(string? relative)
    {
        if (string.IsNullOrEmpty(relative)) return;
        var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), relative);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string extension)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, 12));
        if (read < 4) return false;
        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            _ => false
        };
    }
}
