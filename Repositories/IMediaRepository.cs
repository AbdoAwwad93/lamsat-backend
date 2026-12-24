using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface IMediaRepository
{
    Task<Product?> GetProductAsync(Guid productId);
    Task<int> GetProductImageCountAsync(Guid productId);
    Task<ProductImage?> GetProductImageAsync(Guid imageId);
    void AddProductImage(ProductImage image);
    void RemoveProductImage(ProductImage image);
    Task SaveChangesAsync();
}
