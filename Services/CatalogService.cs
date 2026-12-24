using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

public class CatalogService
{
    private readonly IUnitOfWork _unitOfWork;
    public CatalogService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<List<CategoryDto>> GetCategoriesAsync() =>
        (await _unitOfWork.Catalog.GetActiveCategoriesAsync())
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.SortOrder))
            .ToList();

    public async Task<List<ProductDto>> GetProductsAsync(string? categorySlug, string? search)
    {
        var settings = await GetSettingsEntityAsync();
        var products = await _unitOfWork.Catalog.GetAvailableProductsAsync(categorySlug, search);
        return products.Select(p => ToDto(p, settings)).ToList();
    }

    public async Task<ProductDto?> GetProductAsync(string slug)
    {
        var settings = await GetSettingsEntityAsync();
        var product = await _unitOfWork.Catalog.GetAvailableProductBySlugAsync(slug);
        return product is null ? null : ToDto(product, settings);
    }

    public async Task<SettingsDto> GetSettingsAsync()
    {
        var s = await GetSettingsEntityAsync();
        return new SettingsDto(s.WhatsappNumber, s.WhatsappGroupUrl, s.FacebookUrl,
            s.DeliveryText, s.DepositPolicyText, s.DefaultDepositPercentage, s.DefaultDeliveryFee);
    }

    // Seeded single row; reads never create settings.
    public async Task<StoreSettings> GetSettingsEntityAsync() =>
        await _unitOfWork.Catalog.GetSettingsAsync() ?? new StoreSettings();

    public static decimal DepositFor(Product product, StoreSettings settings) =>
        product.DepositAmount ?? Math.Round(product.Price * settings.DefaultDepositPercentage / 100m, 2, MidpointRounding.AwayFromZero);

    private static ProductDto ToDto(Product p, StoreSettings settings)
    {
        var deposit = DepositFor(p, settings);
        return new ProductDto(
            p.Id, p.Name, p.Slug, p.Description, p.Price, deposit,
            p.Price + settings.DefaultDeliveryFee - deposit, // BalanceAfterDeposit
            p.Dimensions, p.Material, p.ProductionTime, p.Colors, p.IsFeatured,
            new CategoryDto(p.Category!.Id, p.Category.Name, p.Category.Slug, p.Category.SortOrder),
            p.Images.OrderBy(i => i.SortOrder)
                .Select(i => new ProductImageDto(i.Id, i.Url, i.AltText, i.SortOrder)).ToList());
    }
}
