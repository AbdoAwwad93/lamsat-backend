using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

public class AdminService
{
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<object> GetOrdersAsync(OrderStatus? status)
    {
        var orders = await _unitOfWork.Admin.GetOrdersAsync(status);
        return orders.Select(order => new
        {
            order.Id,
            order.OrderNumber,
            order.Type,
            order.Status,
            order.ItemDescription,
            order.ChosenColor,
            order.TotalPrice,
            order.DepositAmount,
            order.DeliveryFee,
            order.GrandTotal,
            order.BalanceAfterDeposit,
            OutstandingAmount = order.GrandTotal - order.Payments
                .Where(payment => payment.Status == PaymentStatus.Confirmed &&
                                  payment.Kind != PaymentKind.Refund)
                .Sum(payment => payment.Amount),
            CustomerName = order.Customer!.Name,
            CustomerPhone = order.Customer.Phone,
            order.DeliveryCity,
            order.DeliveryAddress,
            order.CustomerNotes,
            order.AdminNotes,
            order.CreatedAt,
            order.DepositConfirmedAt,
            Items = order.Items.OrderBy(item => item.CreatedAt)
                .Select(item => OrderService.ToItemDto(item)).ToList(),
            DepositPaid = order.Payments
                .Where(payment => payment.Kind == PaymentKind.Deposit &&
                                  payment.Status == PaymentStatus.Confirmed)
                .Sum(payment => payment.Amount),
            Payments = order.Payments.OrderBy(payment => payment.CreatedAt).Select(payment => new
            {
                payment.Id,
                payment.Kind,
                payment.Method,
                payment.Status,
                payment.Amount,
                payment.Reference,
                payment.CreatedAt,
                payment.ConfirmedAt
            }),
            PaymentReceipt = order.PaymentReceipt is null ? null : new
            {
                order.PaymentReceipt.Id,
                Url = $"/api/admin/orders/{order.Id}/payment-receipt",
                order.PaymentReceipt.CreatedAt
            }
        }).ToList();
    }

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.PendingConfirmation] = new[] { OrderStatus.AwaitingDeposit, OrderStatus.Cancelled },
        [OrderStatus.AwaitingDeposit] = new[] { OrderStatus.InProduction, OrderStatus.Cancelled },
        [OrderStatus.InProduction] = new[] { OrderStatus.ReadyForDelivery, OrderStatus.Cancelled },
        [OrderStatus.ReadyForDelivery] = new[] { OrderStatus.Delivered, OrderStatus.Cancelled },
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    private static decimal ConfirmedDeposit(Order order) =>
        order.Payments
            .Where(payment => payment.Kind == PaymentKind.Deposit &&
                              payment.Status == PaymentStatus.Confirmed)
            .Sum(payment => payment.Amount);

    private static decimal OutstandingBalance(Order order) =>
        order.GrandTotal - order.Payments
            .Where(payment => payment.Status == PaymentStatus.Confirmed &&
                              payment.Kind != PaymentKind.Refund)
            .Sum(payment => payment.Amount);

    private static string? ValidatePayment(
        Order order, PaymentKind kind, PaymentMethod method, decimal amount)
    {
        if (order.Status == OrderStatus.Cancelled)
            return "لا يمكن تسجيل دفعة لطلب ملغي.";
        if (amount < 0.01m || amount > 1_000_000m)
            return "مبلغ الدفعة غير صحيح.";
        if (!Enum.IsDefined(typeof(PaymentMethod), method))
            return "طريقة الدفع غير صحيحة.";
        if (kind == PaymentKind.Refund)
            return "الاسترداد لسه مش مدعوم في النسخة دي.";

        var confirmedDeposit = ConfirmedDeposit(order);
        if (kind == PaymentKind.Deposit)
        {
            if (method == PaymentMethod.CashOnDelivery)
                return "العربون ما ينفعش يكون كاش عند الاستلام.";
            var remainingDeposit = order.DepositAmount - confirmedDeposit;
            if (remainingDeposit <= 0)
                return "العربون اتأكد بالكامل بالفعل.";
            if (amount > remainingDeposit)
                return "مبلغ الدفعة أكبر من العربون المتبقي.";
            return null;
        }

        if (kind == PaymentKind.Balance)
        {
            if (confirmedDeposit < order.DepositAmount)
                return "لازم العربون يتأكد بالكامل قبل تسجيل باقي المبلغ.";
            var outstanding = OutstandingBalance(order);
            if (outstanding <= 0)
                return "تم سداد الطلب بالكامل.";
            if (amount > outstanding)
                return "مبلغ الدفعة أكبر من المبلغ المتبقي.";
            return null;
        }

        return "نوع الدفعة غير صحيح.";
    }

    public Task<string?> UpdateOrderStatusAsync(Guid id, UpdateOrderStatusRequest request) =>
        _unitOfWork.ExecuteInTransactionAsync<string?>(async () =>
        {
            if (!await _unitOfWork.Admin.LockOrderForUpdateAsync(id))
                return "الطلب مش موجود.";
            var order = await _unitOfWork.Admin.GetOrderWithPaymentsAsync(id);
            if (order is null) return "الطلب مش موجود.";
            if (!AllowedTransitions[order.Status].Contains(request.Status))
                return "الانتقال ده مش مسموح من حالة الطلب الحالية.";

            if (request.Status == OrderStatus.InProduction)
            {
                var confirmedDeposit = ConfirmedDeposit(order);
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
            if (request.Status == OrderStatus.Delivered)
            {
                if (OutstandingBalance(order) > 0)
                    return "لازم يتأكد سداد باقي المبلغ قبل التسليم.";
                order.DeliveredAt = DateTime.UtcNow;
            }

            order.Status = request.Status;
            order.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Admin.SaveChangesAsync();
            return null;
        });

    public Task<string?> RecordPaymentAsync(Guid orderId, RecordPaymentRequest request) =>
        _unitOfWork.ExecuteInTransactionAsync<string?>(async () =>
        {
            if (!await _unitOfWork.Admin.LockOrderForUpdateAsync(orderId))
                return "الطلب مش موجود.";
            var order = await _unitOfWork.Admin.GetOrderWithPaymentsAsync(orderId);
            if (order is null) return "الطلب مش موجود.";

            var validationError = ValidatePayment(order, request.Kind, request.Method, request.Amount);
            if (validationError is not null) return validationError;

            _unitOfWork.Admin.AddPayment(new Payment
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
            await _unitOfWork.Admin.SaveChangesAsync();
            return null;
        });

    public Task<(bool Found, string? Error)> ConfirmPaymentAsync(Guid paymentId) =>
        _unitOfWork.ExecuteInTransactionAsync<(bool Found, string? Error)>(async () =>
        {
            var orderId = await _unitOfWork.Admin.GetPaymentOrderIdAsync(paymentId);
            if (orderId is null) return (false, null);
            if (!await _unitOfWork.Admin.LockOrderForUpdateAsync(orderId.Value))
                return (false, null);

            var order = await _unitOfWork.Admin.GetOrderWithPaymentsAsync(orderId.Value);
            var payment = await _unitOfWork.Admin.GetPaymentAsync(paymentId);
            if (order is null || payment is null) return (false, null);
            if (payment.Status != PaymentStatus.Pending)
                return (true, "الدفعة لم تعد معلقة.");

            var validationError = ValidatePayment(order, payment.Kind, payment.Method, payment.Amount);
            if (validationError is not null) return (true, validationError);

            payment.Status = PaymentStatus.Confirmed;
            payment.ConfirmedAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Admin.SaveChangesAsync();
            return (true, null);
        });

    public async Task<object> GetCustomRequestsAsync(CustomRequestStatus? status)
    {
        var requests = await _unitOfWork.Admin.GetCustomRequestsAsync(status);
        return requests.Select(request => new
        {
            request.Id,
            request.Status,
            request.PieceType,
            request.Description,
            request.Colors,
            request.ColorNote,
            request.Size,
            request.Handle,
            request.Lining,
            request.Zipper,
            request.Notes,
            ReferenceImageUrl = request.ReferenceImagePublicId is null
                ? request.ReferenceImageUrl
                : $"/api/admin/custom-requests/{request.Id}/reference-image",
            ReferenceImages = request.ReferenceImages.OrderBy(image => image.CreatedAt).Select(image => new
            {
                image.Id,
                Url = $"/api/admin/custom-requests/{request.Id}/reference-images/{image.Id}",
                image.CreatedAt
            }),
            request.QuotedPrice,
            request.QuotedDepositAmount,
            request.QuotedProductionTime,
            request.AdminNotes,
            CustomerName = request.Customer!.Name,
            CustomerPhone = request.Customer.Phone,
            request.CreatedAt
        }).ToList();
    }

    public Task<object> GetProductsAsync() => _unitOfWork.Admin.GetProductsAsync();

    public Task<string?> QuoteCustomRequestAsync(Guid id, QuoteCustomRequestRequest request) =>
        _unitOfWork.ExecuteInTransactionAsync<string?>(async () =>
        {
            if (!await _unitOfWork.Admin.LockCustomRequestForUpdateAsync(id))
                return "طلب التصميم مش موجود.";
            var customRequest = await _unitOfWork.Admin.GetCustomRequestAsync(id);
            if (customRequest is null) return "طلب التصميم مش موجود.";
            if (customRequest.Status is CustomRequestStatus.Accepted or CustomRequestStatus.Rejected
                or CustomRequestStatus.Withdrawn)
                return "الطلب ده اتقفل خلاص.";
            if (request.DepositAmount is not null && request.DepositAmount > request.Price)
                return "العربون ما ينفعش يكون أكبر من السعر.";

            var settings = await _unitOfWork.Admin.GetSettingsAsync() ?? new StoreSettings();
            customRequest.QuotedPrice = request.Price;
            customRequest.QuotedDepositAmount = request.DepositAmount ??
                Math.Round(request.Price * settings.DefaultDepositPercentage / 100m, 2, MidpointRounding.AwayFromZero);
            customRequest.QuotedProductionTime = request.ProductionTime;
            customRequest.QuotedAt = DateTime.UtcNow;
            if (request.AdminNotes is not null) customRequest.AdminNotes = request.AdminNotes;
            customRequest.Status = CustomRequestStatus.Quoted;
            customRequest.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Admin.SaveChangesAsync();
            return null;
        });

    public Task<string?> UpdateCustomRequestStatusAsync(
        Guid id, UpdateCustomRequestStatusRequest request) =>
        _unitOfWork.ExecuteInTransactionAsync<string?>(async () =>
        {
            if (!await _unitOfWork.Admin.LockCustomRequestForUpdateAsync(id))
                return "طلب التصميم مش موجود.";
            var customRequest = await _unitOfWork.Admin.GetCustomRequestAsync(id);
            if (customRequest is null) return "طلب التصميم مش موجود.";
            var allowed = customRequest.Status switch
            {
                CustomRequestStatus.New => new[]
                    { CustomRequestStatus.Contacted, CustomRequestStatus.Rejected, CustomRequestStatus.Withdrawn },
                CustomRequestStatus.Contacted => new[]
                    { CustomRequestStatus.Rejected, CustomRequestStatus.Withdrawn },
                CustomRequestStatus.Quoted => new[]
                    { CustomRequestStatus.Rejected, CustomRequestStatus.Withdrawn },
                _ => Array.Empty<CustomRequestStatus>()
            };
            if (!allowed.Contains(request.Status))
                return "الانتقال ده مش مسموح من حالة الطلب الحالية.";
            customRequest.Status = request.Status;
            if (request.AdminNotes is not null) customRequest.AdminNotes = request.AdminNotes;
            customRequest.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Admin.SaveChangesAsync();
            return null;
        });

    public Task<(string? OrderNumber, string? Error)> ConvertCustomRequestAsync(Guid id) =>
        _unitOfWork.ExecuteInTransactionAsync<(string? OrderNumber, string? Error)>(async () =>
        {
            if (!await _unitOfWork.Admin.LockCustomRequestForUpdateAsync(id))
                return ((string?)null, "طلب التصميم مش موجود.");
            var customRequest = await _unitOfWork.Admin.GetCustomRequestWithCustomerAsync(id);
            if (customRequest is null) return ((string?)null, "طلب التصميم مش موجود.");
            if (customRequest.Status != CustomRequestStatus.Quoted || customRequest.QuotedPrice is null)
                return ((string?)null, "لازم الطلب يكون متسعر الأول قبل التحويل لطلب.");
            if (await _unitOfWork.Admin.OrderExistsForCustomRequestAsync(id))
                return ((string?)null, "الطلب ده اتحول لطلب قبل كده.");

            var settings = await _unitOfWork.Admin.GetSettingsAsync() ?? new StoreSettings();
            var order = new Order
            {
                OrderNumber = await _unitOfWork.Orders.NextOrderNumberAsync(DateTime.UtcNow.Year),
                Type = OrderType.CustomDesign,
                Status = OrderStatus.AwaitingDeposit,
                CustomerId = customRequest.CustomerId,
                CustomRequestId = customRequest.Id,
                ItemDescription = $"{customRequest.PieceType}: {customRequest.Description}",
                ChosenColor = customRequest.Colors.FirstOrDefault(),
                CustomerNotes = customRequest.Notes,
                TotalPrice = customRequest.QuotedPrice.Value,
                DepositAmount = customRequest.QuotedDepositAmount ?? 0,
                DeliveryFee = settings.DefaultDeliveryFee,
                DeliveryCity = customRequest.Customer?.City,
                DeliveryAddress = customRequest.Customer?.Address,
                Items = new List<OrderItem>
                {
                    new()
                    {
                        ProductName = $"{customRequest.PieceType}: {customRequest.Description}",
                        Color = customRequest.Colors.FirstOrDefault(),
                        Quantity = 1,
                        UnitPrice = customRequest.QuotedPrice.Value,
                        LineTotal = customRequest.QuotedPrice.Value,
                        DepositAmount = customRequest.QuotedDepositAmount ?? 0
                    }
                }
            };
            _unitOfWork.Orders.AddOrder(order);
            customRequest.Status = CustomRequestStatus.Accepted;
            customRequest.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Admin.SaveChangesAsync();
            return (order.OrderNumber, (string?)null);
        });

    public async Task<(Guid? Id, string? Error)> CreateCategoryAsync(SaveCategoryRequest request)
    {
        if (await _unitOfWork.Admin.CategorySlugExistsAsync(request.Slug))
            return (null, "الـ slug ده مستخدم قبل كده.");
        var category = new Category
        {
            Name = request.Name.Trim(), Slug = request.Slug.Trim().ToLowerInvariant(),
            SortOrder = request.SortOrder, IsActive = request.IsActive
        };
        _unitOfWork.Admin.AddCategory(category);
        await _unitOfWork.Admin.SaveChangesAsync();
        return (category.Id, null);
    }

    public async Task<string?> UpdateCategoryAsync(Guid id, SaveCategoryRequest request)
    {
        var category = await _unitOfWork.Admin.GetCategoryAsync(id);
        if (category is null) return "التصنيف مش موجود.";
        if (await _unitOfWork.Admin.CategorySlugExistsAsync(request.Slug, id))
            return "الـ slug ده مستخدم قبل كده.";
        category.Name = request.Name.Trim();
        category.Slug = request.Slug.Trim().ToLowerInvariant();
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Admin.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteCategoryAsync(Guid id)
    {
        var category = await _unitOfWork.Admin.GetCategoryAsync(id);
        if (category is null) return "التصنيف مش موجود.";
        if (await _unitOfWork.Admin.CategoryHasProductsAsync(id))
            return "التصنيف فيه منتجات، انقلها الأول أو عطله بدل الحذف.";
        _unitOfWork.Admin.RemoveCategory(category);
        await _unitOfWork.Admin.SaveChangesAsync();
        return null;
    }

    public async Task<(Guid? Id, string? Error)> CreateProductAsync(SaveProductRequest request)
    {
        var error = await ValidateProductAsync(request, null);
        if (error is not null) return (null, error);
        var product = new Product();
        ApplyProduct(product, request);
        _unitOfWork.Admin.AddProduct(product);
        await _unitOfWork.Admin.SaveChangesAsync();
        return (product.Id, null);
    }

    public async Task<string?> UpdateProductAsync(Guid id, SaveProductRequest request)
    {
        var product = await _unitOfWork.Admin.GetProductAsync(id);
        if (product is null) return "المنتج مش موجود.";
        var error = await ValidateProductAsync(request, id);
        if (error is not null) return error;
        ApplyProduct(product, request);
        product.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Admin.SaveChangesAsync();
        return null;
    }

    public async Task<bool> DeleteProductAsync(Guid id)
    {
        var product = await _unitOfWork.Admin.GetProductAsync(id);
        if (product is null) return false;
        product.Status = DesignStatus.Archived;
        product.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Admin.SaveChangesAsync();
        return true;
    }

    private async Task<string?> ValidateProductAsync(SaveProductRequest request, Guid? excludeId)
    {
        if (!await _unitOfWork.Admin.CategoryExistsAsync(request.CategoryId))
            return "التصنيف مش موجود.";
        if (await _unitOfWork.Admin.ProductSlugExistsAsync(request.Slug, excludeId))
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
        product.Colors = request.Colors.Where(color => !string.IsNullOrWhiteSpace(color))
            .Select(color => color.Trim()).Distinct().Take(20).ToList();
        product.Status = request.Status;
        product.IsFeatured = request.IsFeatured;
        product.SortOrder = request.SortOrder;
    }

    public async Task UpdateSettingsAsync(UpdateSettingsRequest request)
    {
        var settings = await _unitOfWork.Admin.GetSettingsForUpdateAsync();
        if (settings is null)
        {
            settings = new StoreSettings();
            _unitOfWork.Admin.AddSettings(settings);
        }
        settings.WhatsappNumber = request.WhatsappNumber.Trim();
        settings.WhatsappGroupUrl = request.WhatsappGroupUrl.Trim();
        settings.FacebookUrl = request.FacebookUrl.Trim();
        settings.DeliveryText = request.DeliveryText;
        settings.DepositPolicyText = request.DepositPolicyText;
        settings.DefaultDepositPercentage = request.DefaultDepositPercentage;
        settings.DefaultDeliveryFee = request.DefaultDeliveryFee;
        settings.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Admin.SaveChangesAsync();
    }

    public async Task<StoreSettings> GetSettingsAsync() =>
        await _unitOfWork.Admin.GetSettingsAsync() ?? new StoreSettings();
}
