using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class MediaRepository(AppDbContext db) : IMediaRepository
{
    public Task<Product?> GetProductAsync(Guid productId) =>
        db.Products.FirstOrDefaultAsync(product => product.Id == productId);

    public Task<int> GetProductImageCountAsync(Guid productId) =>
        db.ProductImages.CountAsync(image => image.ProductId == productId);

    public Task<ProductImage?> GetProductImageAsync(Guid imageId) =>
        db.ProductImages.FirstOrDefaultAsync(image => image.Id == imageId);

    public void AddProductImage(ProductImage image) => db.ProductImages.Add(image);

    public void RemoveProductImage(ProductImage image) => db.ProductImages.Remove(image);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
