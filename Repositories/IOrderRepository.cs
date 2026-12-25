using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface IOrderRepository
{
    Task<Product?> GetAvailableProductAsync(Guid productId);
    Task<List<Product>> GetAvailableProductsAsync(List<Guid> productIds);
    Task<Order?> GetOrderForInvoiceAsync(Guid orderId);
    Task<Customer> GetOrCreateCustomerAsync(Customer customer);
    void AddOrder(Order order);
    void AddCustomRequest(CustomRequest customRequest);
    Task<string> NextOrderNumberAsync(int year);
    Task SaveChangesAsync();
}
