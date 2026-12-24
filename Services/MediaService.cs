using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;
using LamsatBeauty.Api.Services.Storage;

namespace LamsatBeauty.Api.Services;

public class MediaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IObjectStorage _storage;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxBytes = 5 * 1024 * 1024;

    public MediaService(IUnitOfWork unitOfWork, IObjectStorage storage)
    {
        _unitOfWork = unitOfWork;
        _storage = storage;
    }

    public async Task<(ProductImage? Image, string? Error)> AddProductImageAsync(
        Guid productId, IFormFile file, string? altText, CancellationToken cancellationToken)
    {
        var product = await _unitOfWork.Media.GetProductAsync(productId);
        if (product is null) return (null, "المنتج مش موجود.");
        var (url, publicId, error) = await SaveAsync(file, "products", cancellationToken);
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

    public async Task<bool> DeleteProductImageAsync(Guid imageId, CancellationToken cancellationToken)
    {
        var image = await _unitOfWork.Media.GetProductImageAsync(imageId);
        if (image is null) return false;
        if (!string.IsNullOrEmpty(image.PublicId))
            await _storage.DeleteAsync(image.PublicId, cancellationToken);
        _unitOfWork.Media.RemoveProductImage(image);
        await _unitOfWork.Media.SaveChangesAsync();
        return true;
    }

    private async Task<(string? Url, string? PublicId, string? Error)> SaveAsync(
        IFormFile file, string folder, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return (null, null, "الملف فاضي.");
        if (file.Length > MaxBytes) return (null, null, "الصورة أكبر من ٥ ميجا.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return (null, null, "الصيغ المسموحة JPG وPNG وWebP بس.");
        if (!await HasValidImageSignatureAsync(file, extension, cancellationToken))
            return (null, null, "الملف ده مش صورة صحيحة.");

        var objectKey = $"uploads/{folder}/{Guid.NewGuid():N}{extension}";
        await using var stream = file.OpenReadStream();
        await _storage.UploadAsync(objectKey, stream, GetContentType(extension), cancellationToken);
        return (_storage.GetPublicUrl(objectKey), objectKey, null);
    }

    private static string GetContentType(string extension) => extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => throw new ArgumentOutOfRangeException(nameof(extension))
    };

    private static async Task<bool> HasValidImageSignatureAsync(
        IFormFile file, string extension, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, 12), cancellationToken);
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
