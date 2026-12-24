using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class CatalogRepository(AppDbContext db) : ICatalogRepository
{
    public Task<List<Category>> GetActiveCategoriesAsync() =>
        db.Categories
            .Where(category => category.IsActive)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name)
            .ToListAsync();

    public Task<List<Product>> GetAvailableProductsAsync(string? categorySlug, string? search)
    {
        var query = db.Products
            .Include(product => product.Category)
            .Include(product => product.Images)
            .Where(product => product.Status == DesignStatus.Available);

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(product => product.Category!.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(product => product.Name.Contains(search) ||
                                           (product.Description != null && product.Description.Contains(search)));

        return query
            .OrderByDescending(product => product.IsFeatured)
            .ThenBy(product => product.SortOrder)
            .ThenByDescending(product => product.CreatedAt)
            .ToListAsync();
    }

    public Task<Product?> GetAvailableProductBySlugAsync(string slug) =>
        db.Products
            .Include(product => product.Category)
            .Include(product => product.Images)
            .FirstOrDefaultAsync(product =>
                product.Slug == slug && product.Status == DesignStatus.Available);

    public Task<StoreSettings?> GetSettingsAsync() =>
        db.StoreSettings.AsNoTracking().FirstOrDefaultAsync();
}
