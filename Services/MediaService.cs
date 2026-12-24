using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;
using LamsatBeauty.Api.Services.Storage;

namespace LamsatBeauty.Api.Services;

public class MediaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IObjectStorage _storage;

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
            await _storage.DeleteAsync(ObjectStorageBucket.ProductImages, image.PublicId, cancellationToken);
        _unitOfWork.Media.RemoveProductImage(image);
        await _unitOfWork.Media.SaveChangesAsync();
        return true;
    }

    private async Task<(string? Url, string? PublicId, string? Error)> SaveAsync(
        IFormFile file, string folder, CancellationToken cancellationToken)
    {
        var (extension, contentType, error) =
            await ImageFileValidator.ValidateAsync(file, cancellationToken);
        if (error is not null) return (null, null, error);

        var objectKey = $"uploads/{folder}/{Guid.NewGuid():N}{extension}";
        await using var stream = file.OpenReadStream();
        await _storage.UploadAsync(
            ObjectStorageBucket.ProductImages, objectKey, stream, contentType!, cancellationToken);
        return (_storage.GetPublicUrl(ObjectStorageBucket.ProductImages, objectKey), objectKey, null);
    }
}
