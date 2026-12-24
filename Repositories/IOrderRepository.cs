using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface IOrderRepository
{
    Task<Product?> GetAvailableProductAsync(Guid productId);
    Task<List<Customer>> FindCustomersByPhoneAsync(string normalizedPhone);
    void AddCustomer(Customer customer);
    void AddOrder(Order order);
    void AddCustomRequest(CustomRequest customRequest);
    Task<string> NextOrderNumberAsync(int year);
    Task SaveChangesAsync();
}
