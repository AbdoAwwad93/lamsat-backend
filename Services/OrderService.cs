using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

public class OrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICustomerUploadTokenService _uploadTokens;

    public OrderService(IUnitOfWork unitOfWork, ICustomerUploadTokenService uploadTokens)
    {
        _unitOfWork = unitOfWork;
        _uploadTokens = uploadTokens;
    }

    public const int MaxOrderLines = 20;
    public const int MaxQuantityPerLine = 20;
    public const int MaxOrderUnits = 50;

    // Returns (created, null) on success or (null, Arabic error) on a
    // validation problem the customer can fix.
    public async Task<(OrderCreatedDto? Created, string? Error)> CreateCatalogOrderAsync(
        CreateOrderRequest request)
    {
        // Normalize the legacy single-product shape into one line.
        var lines = request.Items is { Count: > 0 }
            ? request.Items
            : request.ProductId is { } productId && productId != Guid.Empty
                ? new List<CreateOrderItemRequest>
                {
                    new() { ProductId = productId, Quantity = 1, Color = request.ChosenColor }
                }
                : new List<CreateOrderItemRequest>();

        if (lines.Count == 0)
            return (null, "اختاري قطعة واحدة على الأقل عشان نعمل الطلب.");
        if (lines.Any(line => line.ProductId == Guid.Empty ||
                              line.Quantity < 1 || line.Quantity > MaxQuantityPerLine))
            return (null, "كمية أي قطعة لازم تكون من 1 لحد 20.");

        // Merge duplicate product + color lines into one line.
        var merged = lines
            .GroupBy(line => (line.ProductId, Color: NormalizeColor(line.Color)))
            .Select(group => new CreateOrderItemRequest
            {
                ProductId = group.Key.ProductId,
                Color = group.Key.Color,
                Quantity = group.Sum(line => line.Quantity)
            })
            .ToList();
        if (merged.Count > MaxOrderLines ||
            merged.Any(line => line.Quantity > MaxQuantityPerLine) ||
            merged.Sum(line => line.Quantity) > MaxOrderUnits)
            return (null, "الطلب كبير شوية، قللي الكميات أو كلمينا على واتساب ونرتبه معاكي.");

        var products = await _unitOfWork.Orders.GetAvailableProductsAsync(
            merged.Select(line => line.ProductId).Distinct().ToList());
        var byId = products.ToDictionary(product => product.Id);
        if (merged.Any(line => !byId.ContainsKey(line.ProductId)))
            return (null, "التصميم ده مش متاح للطلب دلوقتي.");

        foreach (var line in merged)
        {
            var product = byId[line.ProductId];
            if (line.Color is not null && product.Colors.Count > 0 &&
                !product.Colors.Any(color =>
                    string.Equals(color.Trim(), line.Color, StringComparison.OrdinalIgnoreCase)))
                return (null, $"اللون ده مش متاح لقطعة {product.Name}، اختاري لون تاني.");
        }

        var settings = await _unitOfWork.Catalog.GetSettingsAsync() ?? new StoreSettings();
        var items = merged.Select(line =>
        {
            var product = byId[line.ProductId];
            var lineTotal = product.Price * line.Quantity;
            return new OrderItem
            {
                ProductId = product.Id,
                ProductSlug = product.Slug,
                ProductName = product.Name,
                Color = line.Color,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
                LineTotal = lineTotal,
                DepositAmount = Math.Min(
                    CatalogService.DepositFor(product, settings) * line.Quantity, lineTotal)
            };
        }).ToList();

        var totalPrice = items.Sum(item => item.LineTotal);
        if (totalPrice > 10_000_000m)
            return (null, "الطلب كبير شوية، قللي الكميات أو كلمينا على واتساب ونرتبه معاكي.");

        return await _unitOfWork.ExecuteInTransactionAsync<(OrderCreatedDto?, string?)>(async () =>
        {
            var customer = await GetOrCreateCustomerAsync(
                request.CustomerName, request.CustomerPhone, request.City, request.Address);
            var order = new Order
            {
                OrderNumber = await _unitOfWork.Orders.NextOrderNumberAsync(DateTime.UtcNow.Year),
                Type = OrderType.CatalogDesign,
                Status = OrderStatus.PendingConfirmation,
                CustomerId = customer.Id,
                Customer = customer,
                // Legacy single-product columns stay filled for one-line
                // orders; multi-line orders keep the summary description.
                ProductId = items.Count == 1 ? items[0].ProductId : null,
                ItemDescription = string.Join("، ", items.Select(item =>
                    item.Quantity > 1 ? $"{item.ProductName} ×{item.Quantity}" : item.ProductName)),
                ChosenColor = items.Count == 1 ? items[0].Color : null,
                CustomerNotes = request.Notes,
                TotalPrice = totalPrice,
                DepositAmount = items.Sum(item => item.DepositAmount),
                DeliveryFee = settings.DefaultDeliveryFee,
                DeliveryCity = request.City,
                DeliveryAddress = request.Address,
                Items = items
            };

            _unitOfWork.Orders.AddOrder(order);
            await _unitOfWork.Orders.SaveChangesAsync();
            var invoice = BuildInvoice(order, settings);
            return (new OrderCreatedDto(order.Id, order.OrderNumber, order.TotalPrice,
                order.DepositAmount, order.DeliveryFee, order.GrandTotal,
                order.BalanceAfterDeposit, order.Status,
                _uploadTokens.CreateToken(order.Id, CustomerUploadPurpose.OrderPaymentReceipt),
                invoice.Items, invoice), null);
        });
    }

    public async Task<OrderInvoiceDto?> GetInvoiceAsync(Guid orderId)
    {
        var order = await _unitOfWork.Orders.GetOrderForInvoiceAsync(orderId);
        if (order is null) return null;
        var settings = await _unitOfWork.Catalog.GetSettingsAsync() ?? new StoreSettings();
        return BuildInvoice(order, settings);
    }

    // Invoice for an order whose Customer, Items and Payments are loaded
    // (fresh orders have no payments yet, which is the correct zero).
    public static OrderInvoiceDto BuildInvoice(Order order, StoreSettings settings)
    {
        var items = order.Items
            .OrderBy(item => item.CreatedAt)
            .Select(ToItemDto)
            .ToList();
        if (items.Count == 0)
        {
            // Order created before order lines existed and not backfilled.
            items.Add(new OrderItemDto(order.ProductId, null, order.ItemDescription,
                order.ChosenColor, 1, order.TotalPrice, order.TotalPrice, order.DepositAmount));
        }

        var confirmed = order.Payments
            .Where(payment => payment.Status == PaymentStatus.Confirmed &&
                              payment.Kind != PaymentKind.Refund)
            .ToList();
        var depositPaid = confirmed
            .Where(payment => payment.Kind == PaymentKind.Deposit)
            .Sum(payment => payment.Amount);
        var amountPaid = confirmed.Sum(payment => payment.Amount);

        return new OrderInvoiceDto(
            order.Id, order.OrderNumber, order.OrderNumber, order.CreatedAt,
            order.Type, order.Status,
            new InvoiceCustomerDto(
                order.Customer?.Name ?? string.Empty,
                order.Customer?.Phone ?? string.Empty,
                order.DeliveryCity ?? order.Customer?.City,
                order.DeliveryAddress ?? order.Customer?.Address),
            items, order.TotalPrice, order.DeliveryFee, order.GrandTotal,
            order.DepositAmount, depositPaid, order.BalanceAfterDeposit,
            amountPaid, Math.Max(0, order.GrandTotal - amountPaid),
            new PaymentInstructionsDto(
                settings.WhatsappNumber, settings.DepositPolicyText, settings.DeliveryText,
                new List<string> { nameof(PaymentMethod.VodafoneCash), nameof(PaymentMethod.InstaPay) },
                new List<string>
                {
                    nameof(PaymentMethod.CashOnDelivery), nameof(PaymentMethod.Cash),
                    nameof(PaymentMethod.VodafoneCash), nameof(PaymentMethod.InstaPay)
                }));
    }

    public static OrderItemDto ToItemDto(OrderItem item) => new(
        item.ProductId, item.ProductSlug, item.ProductName, item.Color,
        item.Quantity, item.UnitPrice, item.LineTotal, item.DepositAmount);

    private static string? NormalizeColor(string? color) =>
        string.IsNullOrWhiteSpace(color) ? null : color.Trim();

    public async Task<CustomRequestCreatedDto> CreateCustomRequestAsync(CreateCustomRequestRequest request)
    {
        var customer = await GetOrCreateCustomerAsync(
            request.CustomerName, request.CustomerPhone, request.City, null);

        var customRequest = new CustomRequest
        {
            CustomerId = customer.Id,
            PieceType = request.PieceType,
            Description = request.Description,
            Colors = request.Colors,
            ColorNote = request.ColorNote,
            Size = request.Size,
            Handle = request.Handle,
            Lining = request.Lining,
            Zipper = request.Zipper,
            Notes = request.Notes
        };

        _unitOfWork.Orders.AddCustomRequest(customRequest);
        await _unitOfWork.Orders.SaveChangesAsync();
        return new CustomRequestCreatedDto(
            customRequest.Id,
            _uploadTokens.CreateToken(customRequest.Id, CustomerUploadPurpose.CustomRequestReference));
    }

    private async Task<Customer> GetOrCreateCustomerAsync(
        string name, string phone, string? city, string? address)
    {
        var normalized = NormalizePhone(phone);
        return await _unitOfWork.Orders.GetOrCreateCustomerAsync(new Customer
        {
            Name = name.Trim(),
            Phone = normalized,
            City = city,
            Address = address
        });
    }

    public bool IsValidEgyptianMobile(string phone)
    {
        var normalized = NormalizePhone(phone);
        return normalized.Length == 11 && normalized.StartsWith("01") &&
               normalized[2] is '0' or '1' or '2' or '5';
    }

    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0020")) digits = digits[4..];
        else if (digits.StartsWith("20") && digits.Length == 12) digits = digits[2..];
        if (!digits.StartsWith("0") && digits.Length == 10) digits = "0" + digits;
        return digits;
    }

}
