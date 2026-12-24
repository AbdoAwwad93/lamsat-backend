using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface ICatalogRepository
{
    Task<List<Category>> GetActiveCategoriesAsync();
    Task<List<Product>> GetAvailableProductsAsync(string? categorySlug, string? search);
    Task<Product?> GetAvailableProductBySlugAsync(string slug);
    Task<StoreSettings?> GetSettingsAsync();
}
