using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface IAdminRepository
{
    Task<bool> HasUsersAsync();
    Task<List<Order>> GetOrdersAsync(OrderStatus? status);
    Task<bool> LockOrderForUpdateAsync(Guid id);
    Task<Order?> GetOrderWithPaymentsAsync(Guid id);
    Task<Order?> GetOrderAsync(Guid id);
    Task<Order?> GetOrderForCustomerUploadAsync(Guid id);
    Task<Guid?> GetPaymentOrderIdAsync(Guid paymentId);
    Task<Payment?> GetPaymentAsync(Guid id);
    Task<bool> LockCustomRequestForUpdateAsync(Guid id);
    Task<List<CustomRequest>> GetCustomRequestsAsync(CustomRequestStatus? status);
    Task<CustomRequest?> GetCustomRequestAsync(Guid id);
    Task<CustomRequest?> GetCustomRequestForCustomerUploadAsync(Guid id);
    Task<int> GetCustomRequestImageCountAsync(Guid customRequestId);
    Task<CustomRequestImage?> GetCustomRequestImageAsync(Guid customRequestId, Guid imageId);
    Task<bool> OrderExistsForCustomRequestAsync(Guid customRequestId);
    Task<PaymentReceipt?> GetPaymentReceiptAsync(Guid orderId);
    Task<object> GetProductsAsync();
    Task<StoreSettings?> GetSettingsForUpdateAsync();
    Task<StoreSettings?> GetSettingsAsync();
    Task<Category?> GetCategoryAsync(Guid id);
    Task<bool> CategorySlugExistsAsync(string slug, Guid? excludeId = null);
    Task<bool> CategoryHasProductsAsync(Guid categoryId);
    Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null);
    Task<bool> CategoryExistsAsync(Guid categoryId);
    Task<Product?> GetProductAsync(Guid id);
    Task<CustomRequest?> GetCustomRequestWithCustomerAsync(Guid id);
    void AddCategory(Category category);
    void RemoveCategory(Category category);
    void AddProduct(Product product);
    void AddPayment(Payment payment);
    void AddPaymentReceipt(PaymentReceipt receipt);
    void AddCustomRequestImage(CustomRequestImage image);
    void AddSettings(StoreSettings settings);
    Task SaveChangesAsync();
}
