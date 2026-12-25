using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Product?> GetAvailableProductAsync(Guid productId) =>
        db.Products.FirstOrDefaultAsync(product =>
            product.Id == productId && product.Status == DesignStatus.Available);

    public Task<List<Product>> GetAvailableProductsAsync(List<Guid> productIds) =>
        db.Products
            .Where(product => productIds.Contains(product.Id) &&
                              product.Status == DesignStatus.Available)
            .ToListAsync();

    public Task<Order?> GetOrderForInvoiceAsync(Guid orderId) =>
        db.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(order => order.Customer)
            .Include(order => order.Items)
            .Include(order => order.Payments)
            .FirstOrDefaultAsync(order => order.Id == orderId);

    public async Task<Customer> GetOrCreateCustomerAsync(Customer customer)
    {
        var insertedIds = await db.Database
            .SqlQuery<Guid>($"""
                INSERT INTO "Customers"
                    ("Id", "Name", "Phone", "City", "Address", "AdminNotes", "CreatedAt", "UpdatedAt")
                VALUES
                    ({customer.Id}, {customer.Name}, {customer.Phone}, {customer.City}, {customer.Address},
                     {customer.AdminNotes}, {customer.CreatedAt}, {customer.UpdatedAt})
                ON CONFLICT ("Phone") DO NOTHING
                RETURNING "Id" AS "Value"
                """)
            .ToListAsync();

        var customerId = insertedIds.SingleOrDefault();
        return customerId == Guid.Empty
            ? await db.Customers.SingleAsync(existing => existing.Phone == customer.Phone)
            : await db.Customers.SingleAsync(existing => existing.Id == customerId);
    }

    public void AddOrder(Order order) => db.Orders.Add(order);

    public void AddCustomRequest(CustomRequest customRequest) => db.CustomRequests.Add(customRequest);

    public async Task<string> NextOrderNumberAsync(int year)
    {
        var next = await db.Database
            .SqlQuery<int>($"""
                INSERT INTO "OrderNumberCounters" ("Year", "LastNumber") VALUES ({year}, 1)
                ON CONFLICT ("Year") DO UPDATE SET "LastNumber" = "OrderNumberCounters"."LastNumber" + 1
                RETURNING "LastNumber"
                """)
            .SingleAsync();
        return $"LB-{year}-{next:D4}";
    }

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
