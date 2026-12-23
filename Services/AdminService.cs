using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.DTOs;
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
                o.TotalPrice, o.DepositAmount, o.DeliveryFee,
                // Explicit arithmetic, not the computed GrandTotal/BalanceAfterDeposit
                // properties: those are ignored by EF and cannot be translated in a projection.
                GrandTotal = o.TotalPrice + o.DeliveryFee,
                BalanceAfterDeposit = o.TotalPrice + o.DeliveryFee - o.DepositAmount,
                OutstandingAmount = o.TotalPrice + o.DeliveryFee - o.Payments
                    .Where(p => p.Status == PaymentStatus.Confirmed && p.Kind != PaymentKind.Refund)
                    .Sum(p => p.Amount),
                CustomerName = o.Customer!.Name, CustomerPhone = o.Customer.Phone,
                o.DeliveryCity, o.DeliveryAddress, o.CustomerNotes, o.AdminNotes,
                o.CreatedAt, o.DepositConfirmedAt,
                Payments = o.Payments.OrderBy(p => p.CreatedAt).Select(p => new
                {
                    p.Id, p.Kind, p.Method, p.Status, p.Amount, p.Reference, p.CreatedAt, p.ConfirmedAt
                })
            })
            .ToListAsync();

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.PendingConfirmation] = new[] { OrderStatus.AwaitingDeposit, OrderStatus.Cancelled },
        [OrderStatus.AwaitingDeposit] = new[] { OrderStatus.InProduction, OrderStatus.Cancelled },
        [OrderStatus.InProduction] = new[] { OrderStatus.ReadyForDelivery, OrderStatus.Cancelled },
        [OrderStatus.ReadyForDelivery] = new[] { OrderStatus.Delivered, OrderStatus.Cancelled },
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    // Returns null on success, or an Arabic error message.
    public async Task<string?> UpdateOrderStatusAsync(Guid id, UpdateOrderStatusRequest request)
    {
        var order = await _db.Orders.Include(o => o.Payments).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return "الطلب مش موجود.";
        if (!AllowedTransitions[order.Status].Contains(request.Status))
            return "الانتقال ده مش مسموح من حالة الطلب الحالية.";

        if (request.Status == OrderStatus.InProduction)
        {
            var confirmedDeposit = order.Payments
                .Where(p => p.Kind == PaymentKind.Deposit && p.Status == PaymentStatus.Confirmed)
                .Sum(p => p.Amount);
            if (confirmedDeposit < order.DepositAmount)
                return "لازم العربون يتأكد الأول قبل بدء التنفيذ.";
            order.DepositConfirmedAt ??= DateTime.UtcNow;
        }

        if (request.Status == OrderStatus.Cancelled)
        {
            if (string.IsNullOrWhiteSpace(request.CancellationReason))
                return "سبب الإلغاء مطلوب.";
            order.CancellationReason = request.CancellationReason;
            order.CancelledAt = DateTime.UtcNow;
        }
        if (request.Status == OrderStatus.Delivered) order.DeliveredAt = DateTime.UtcNow;

        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> RecordPaymentAsync(Guid orderId, RecordPaymentRequest request)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order is null) return "الطلب مش موجود.";
        if (request.Kind == PaymentKind.Deposit && request.Method == PaymentMethod.CashOnDelivery)
            return "العربون ما ينفعش يكون كاش عند الاستلام.";
        if (request.Kind == PaymentKind.Refund)
            return "الاسترداد لسه مش مدعوم في النسخة دي.";

        _db.Payments.Add(new Payment
        {
            OrderId = orderId,
            Kind = request.Kind,
            Method = request.Method,
            Amount = request.Amount,
            Reference = request.Reference,
            AdminNotes = request.AdminNotes,
            Status = request.ConfirmNow ? PaymentStatus.Confirmed : PaymentStatus.Pending,
            ConfirmedAt = request.ConfirmNow ? DateTime.UtcNow : null
        });
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<bool> ConfirmPaymentAsync(Guid paymentId)
    {
        var payment = await _db.Payments.FindAsync(paymentId);
        if (payment is null) return false;
        payment.Status = PaymentStatus.Confirmed;
        payment.ConfirmedAt = DateTime.UtcNow;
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

    public async Task<(Guid? Id, string? Error)> CreateCategoryAsync(SaveCategoryRequest request)
    {
        if (await _db.Categories.AnyAsync(c => c.Slug == request.Slug))
            return (null, "الـ slug ده مستخدم قبل كده.");
        var category = new Category
        {
            Name = request.Name.Trim(), Slug = request.Slug.Trim().ToLowerInvariant(),
            SortOrder = request.SortOrder, IsActive = request.IsActive
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return (category.Id, null);
    }

    public async Task<string?> UpdateCategoryAsync(Guid id, SaveCategoryRequest request)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return "التصنيف مش موجود.";
        if (await _db.Categories.AnyAsync(c => c.Slug == request.Slug && c.Id != id))
            return "الـ slug ده مستخدم قبل كده.";
        category.Name = request.Name.Trim();
        category.Slug = request.Slug.Trim().ToLowerInvariant();
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteCategoryAsync(Guid id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return "التصنيف مش موجود.";
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
            return "التصنيف فيه منتجات، انقلها الأول أو عطله بدل الحذف.";
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<(Guid? Id, string? Error)> CreateProductAsync(SaveProductRequest request)
    {
        var error = await ValidateProductAsync(request, null);
        if (error is not null) return (null, error);
        var product = new Product();
        ApplyProduct(product, request);
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return (product.Id, null);
    }

    public async Task<string?> UpdateProductAsync(Guid id, SaveProductRequest request)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return "المنتج مش موجود.";
        var error = await ValidateProductAsync(request, id);
        if (error is not null) return error;
        ApplyProduct(product, request);
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<bool> DeleteProductAsync(Guid id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return false;
        // Orders keep their snapshots; archive instead of breaking history references.
        product.Status = DesignStatus.Archived;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<string?> ValidateProductAsync(SaveProductRequest request, Guid? excludeId)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return "التصنيف مش موجود.";
        if (await _db.Products.AnyAsync(p => p.Slug == request.Slug && p.Id != excludeId))
            return "الـ slug ده مستخدم قبل كده.";
        if (request.DepositAmount is not null && request.DepositAmount > request.Price)
            return "العربون ما ينفعش يكون أكبر من السعر.";
        return null;
    }

    private static void ApplyProduct(Product product, SaveProductRequest request)
    {
        product.CategoryId = request.CategoryId;
        product.Name = request.Name.Trim();
        product.Slug = request.Slug.Trim().ToLowerInvariant();
        product.Description = request.Description;
        product.Price = request.Price;
        product.DepositAmount = request.DepositAmount;
        product.Dimensions = request.Dimensions;
        product.Material = request.Material;
        product.ProductionTime = request.ProductionTime;
        product.Colors = request.Colors.Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim()).Distinct().Take(20).ToList();
        product.Status = request.Status;
        product.IsFeatured = request.IsFeatured;
        product.SortOrder = request.SortOrder;
    }

    public async Task UpdateSettingsAsync(UpdateSettingsRequest request)
    {
        var settings = await _db.StoreSettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new StoreSettings();
            _db.StoreSettings.Add(settings);
        }
        settings.WhatsappNumber = request.WhatsappNumber.Trim();
        settings.WhatsappGroupUrl = request.WhatsappGroupUrl.Trim();
        settings.FacebookUrl = request.FacebookUrl.Trim();
        settings.DeliveryText = request.DeliveryText;
        settings.DepositPolicyText = request.DepositPolicyText;
        settings.DefaultDepositPercentage = request.DefaultDepositPercentage;
        settings.DefaultDeliveryFee = request.DefaultDeliveryFee;
        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<StoreSettings> GetSettingsAsync() =>
        await _db.StoreSettings.FirstOrDefaultAsync() ?? new StoreSettings();
}
