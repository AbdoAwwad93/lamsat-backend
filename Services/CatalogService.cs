using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Services;

public class CatalogService
{
    private readonly AppDbContext _db;
    public CatalogService(AppDbContext db) => _db = db;

    public async Task<List<CategoryDto>> GetCategoriesAsync() =>
        await _db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.SortOrder))
            .ToListAsync();

    public async Task<List<ProductDto>> GetProductsAsync(string? categorySlug, string? search)
    {
        var settings = await GetSettingsEntityAsync();
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Where(p => p.Status == DesignStatus.Available);

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(p => p.Category!.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) ||
                                     (p.Description != null && p.Description.Contains(search)));

        var products = await query
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.SortOrder)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        return products.Select(p => ToDto(p, settings)).ToList();
    }

    public async Task<ProductDto?> GetProductAsync(string slug)
    {
        var settings = await GetSettingsEntityAsync();
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.Status == DesignStatus.Available);
        return product is null ? null : ToDto(product, settings);
    }

    public async Task<SettingsDto> GetSettingsAsync()
    {
        var s = await GetSettingsEntityAsync();
        return new SettingsDto(s.WhatsappNumber, s.WhatsappGroupUrl, s.FacebookUrl,
            s.DeliveryText, s.DepositPolicyText, s.DefaultDepositPercentage, s.DefaultDeliveryFee);
    }

    public async Task<StoreSettings> GetSettingsEntityAsync()
    {
        var settings = await _db.StoreSettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new StoreSettings();
            _db.StoreSettings.Add(settings);
            await _db.SaveChangesAsync();
        }
        return settings;
    }

    public static decimal DepositFor(Product product, StoreSettings settings) =>
        product.DepositAmount ?? Math.Round(product.Price * settings.DefaultDepositPercentage / 100m, 2);

    private static ProductDto ToDto(Product p, StoreSettings settings)
    {
        var deposit = DepositFor(p, settings);
        return new ProductDto(
            p.Id, p.Name, p.Slug, p.Description, p.Price, deposit,
            p.Price + settings.DefaultDeliveryFee - deposit,
            p.Dimensions, p.Material, p.ProductionTime, p.Colors, p.IsFeatured,
            new CategoryDto(p.Category!.Id, p.Category.Name, p.Category.Slug, p.Category.SortOrder),
            p.Images.OrderBy(i => i.SortOrder)
                .Select(i => new ProductImageDto(i.Id, i.Url, i.AltText, i.SortOrder)).ToList());
    }
}
