using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Services;

public class AdminService
{
    private readonly AppDbContext _db;
    public AdminService(AppDbContext db) => _db = db;

    public async Task<object> GetOrdersAsync(OrderStatus? status) =>
        await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Payments)
            .Where(o => status == null || o.Status == status)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id, o.OrderNumber, o.Type, o.Status, o.ItemDescription, o.ChosenColor,
                o.TotalPrice, o.DepositAmount, o.DeliveryFee, o.RemainingAmount,
                CustomerName = o.Customer!.Name, CustomerPhone = o.Customer.Phone,
                o.DeliveryCity, o.DeliveryAddress, o.CustomerNotes, o.AdminNotes,
                o.CreatedAt, o.DepositConfirmedAt,
                Payments = o.Payments.OrderBy(p => p.CreatedAt).Select(p => new
                {
                    p.Id, p.Kind, p.Method, p.Status, p.Amount, p.Reference, p.CreatedAt, p.ConfirmedAt
                })
            })
            .ToListAsync();

    public async Task<bool> UpdateOrderStatusAsync(Guid id, OrderStatus status)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order is null) return false;
        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        if (status == OrderStatus.Delivered) order.DeliveredAt = DateTime.UtcNow;
        if (status == OrderStatus.Cancelled) order.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<object> GetCustomRequestsAsync(CustomRequestStatus? status) =>
        await _db.CustomRequests
            .Include(r => r.Customer)
            .Where(r => status == null || r.Status == status)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id, r.Status, r.PieceType, r.Description, r.Colors, r.ColorNote, r.Size,
                r.Handle, r.Lining, r.Zipper, r.Notes, r.ReferenceImageUrl,
                r.QuotedPrice, r.QuotedDepositAmount, r.QuotedProductionTime, r.AdminNotes,
                CustomerName = r.Customer!.Name, CustomerPhone = r.Customer.Phone,
                r.CreatedAt
            })
            .ToListAsync();

    // Projected, not entities: Product.Category.Products would cycle in JSON.
    public async Task<object> GetProductsAsync() =>
        await _db.Products
            .OrderBy(p => p.SortOrder).ThenByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id, p.CategoryId,
                CategoryName = p.Category!.Name,
                p.Name, p.Slug, p.Description, p.Price, p.DepositAmount,
                p.Dimensions, p.Material, p.ProductionTime, p.Colors,
                p.Status, p.IsFeatured, p.SortOrder, p.CreatedAt, p.UpdatedAt,
                Images = p.Images.OrderBy(i => i.SortOrder).Select(i => new
                {
                    i.Id, i.Url, i.PublicId, i.AltText, i.SortOrder
                })
            })
            .ToListAsync();

    public async Task<StoreSettings> GetSettingsAsync() =>
        await _db.StoreSettings.FirstOrDefaultAsync() ?? new StoreSettings();
}
