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

    public async Task<StoreSettings> GetSettingsAsync() =>
        await _db.StoreSettings.FirstOrDefaultAsync() ?? new StoreSettings();
}
