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

    public async Task<OrderCreatedDto?> CreateCatalogOrderAsync(CreateOrderRequest request)
    {
        var product = await _unitOfWork.Orders.GetAvailableProductAsync(request.ProductId);
        if (product is null) return null;

        var settings = await _unitOfWork.Catalog.GetSettingsAsync() ?? new StoreSettings();
        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var customer = await GetOrCreateCustomerAsync(
                request.CustomerName, request.CustomerPhone, request.City, request.Address);
            var order = new Order
            {
                OrderNumber = await _unitOfWork.Orders.NextOrderNumberAsync(DateTime.UtcNow.Year),
                Type = OrderType.CatalogDesign,
                Status = OrderStatus.PendingConfirmation,
                CustomerId = customer.Id,
                ProductId = product.Id,
                ItemDescription = product.Name,
                ChosenColor = request.ChosenColor,
                CustomerNotes = request.Notes,
                TotalPrice = product.Price,
                DepositAmount = CatalogService.DepositFor(product, settings),
                DeliveryFee = settings.DefaultDeliveryFee,
                DeliveryCity = request.City,
                DeliveryAddress = request.Address
            };

            _unitOfWork.Orders.AddOrder(order);
            await _unitOfWork.Orders.SaveChangesAsync();
            return new OrderCreatedDto(order.OrderNumber, order.TotalPrice, order.DepositAmount,
                order.DeliveryFee, order.GrandTotal, order.BalanceAfterDeposit, order.Status,
                _uploadTokens.CreateToken(order.Id, CustomerUploadPurpose.OrderPaymentReceipt));
        });
    }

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
