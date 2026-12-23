using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Services;

public class OrderService
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;

    public OrderService(AppDbContext db, CatalogService catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    public async Task<OrderCreatedDto?> CreateCatalogOrderAsync(CreateOrderRequest request)
    {
        var product = await _db.Products.FirstOrDefaultAsync(
            p => p.Id == request.ProductId && p.Status == DesignStatus.Available);
        if (product is null) return null;

        var settings = await _catalog.GetSettingsEntityAsync();
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var customer = await GetOrCreateCustomerAsync(
            request.CustomerName, request.CustomerPhone, request.City, request.Address);

        var order = new Order
        {
            OrderNumber = await NextOrderNumberAsync(),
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

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new OrderCreatedDto(order.OrderNumber, order.TotalPrice, order.DepositAmount,
            order.DeliveryFee, order.GrandTotal, order.BalanceAfterDeposit, order.Status);
    }

    public async Task<Guid> CreateCustomRequestAsync(CreateCustomRequestRequest request)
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

        _db.CustomRequests.Add(customRequest);
        await _db.SaveChangesAsync();
        return customRequest.Id;
    }

    public async Task<Customer> GetOrCreateCustomerAsync(
        string name, string phone, string? city, string? address)
    {
        var normalized = NormalizePhone(phone);
        var matches = await _db.Customers.Where(c => c.Phone == normalized).Take(2).ToListAsync();
        var customer = matches.Count == 1 ? matches[0] : null;
        if (customer is null)
        {
            customer = new Customer { Name = name.Trim(), Phone = normalized, City = city, Address = address };
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
        }
        return customer;
    }

    public static bool IsValidEgyptianMobile(string phone)
    {
        var normalized = NormalizePhone(phone);
        return normalized.Length == 11 && normalized.StartsWith("01") &&
               normalized[2] is '0' or '1' or '2' or '5';
    }

    public static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0020")) digits = digits[4..];
        else if (digits.StartsWith("20") && digits.Length == 12) digits = digits[2..];
        if (!digits.StartsWith("0") && digits.Length == 10) digits = "0" + digits;
        return digits;
    }

    private async Task<string> NextOrderNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var next = await _db.Database
            .SqlQuery<int>($"""
                INSERT INTO "OrderNumberCounters" ("Year", "LastNumber") VALUES ({year}, 1)
                ON CONFLICT ("Year") DO UPDATE SET "LastNumber" = "OrderNumberCounters"."LastNumber" + 1
                RETURNING "LastNumber"
                """)
            .SingleAsync();
        return $"LB-{year}-{next:D4}";
    }
}
