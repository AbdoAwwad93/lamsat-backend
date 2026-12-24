using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Product?> GetAvailableProductAsync(Guid productId) =>
        db.Products.FirstOrDefaultAsync(product =>
            product.Id == productId && product.Status == DesignStatus.Available);

    public Task<List<Customer>> FindCustomersByPhoneAsync(string normalizedPhone) =>
        db.Customers.Where(customer => customer.Phone == normalizedPhone)
            .Take(2)
            .ToListAsync();

    public void AddCustomer(Customer customer) => db.Customers.Add(customer);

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
