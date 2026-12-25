using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class AdminRepository(AppDbContext db) : IAdminRepository
{
    public Task<bool> HasUsersAsync() => db.Users.AnyAsync();

    public async Task<List<Order>> GetOrdersAsync(OrderStatus? status) =>
        await db.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(order => order.Customer)
            .Include(order => order.Items)
            .Include(order => order.Payments)
            .Include(order => order.PaymentReceipt)
            .Where(order => status == null || order.Status == status)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();

    public async Task<bool> LockOrderForUpdateAsync(Guid id)
    {
        var rows = await db.Database
            .SqlQuery<int>($"""SELECT 1 AS "Value" FROM "Orders" WHERE "Id" = {id} FOR UPDATE""")
            .ToListAsync();
        return rows.Count > 0;
    }

    public Task<Order?> GetOrderWithPaymentsAsync(Guid id) =>
        db.Orders.Include(order => order.Payments).FirstOrDefaultAsync(order => order.Id == id);

    public Task<Order?> GetOrderAsync(Guid id) =>
        db.Orders.FirstOrDefaultAsync(order => order.Id == id);

    public Task<Order?> GetOrderForCustomerUploadAsync(Guid id) =>
        db.Orders.AsNoTracking().FirstOrDefaultAsync(order => order.Id == id);

    public Task<Guid?> GetPaymentOrderIdAsync(Guid paymentId) =>
        db.Payments.Where(payment => payment.Id == paymentId)
            .Select(payment => (Guid?)payment.OrderId)
            .SingleOrDefaultAsync();

    public Task<Payment?> GetPaymentAsync(Guid id) =>
        db.Payments.FirstOrDefaultAsync(payment => payment.Id == id);

    public async Task<bool> LockCustomRequestForUpdateAsync(Guid id)
    {
        var rows = await db.Database
            .SqlQuery<int>($"""SELECT 1 AS "Value" FROM "CustomRequests" WHERE "Id" = {id} FOR UPDATE""")
            .ToListAsync();
        return rows.Count > 0;
    }

    public async Task<List<CustomRequest>> GetCustomRequestsAsync(CustomRequestStatus? status) =>
        await db.CustomRequests
            .AsNoTracking()
            .Include(request => request.Customer)
            .Include(request => request.ReferenceImages)
            .Where(request => status == null || request.Status == status)
            .OrderByDescending(request => request.CreatedAt)
            .ToListAsync();

    public Task<CustomRequest?> GetCustomRequestAsync(Guid id) =>
        db.CustomRequests.FirstOrDefaultAsync(request => request.Id == id);

    public Task<CustomRequest?> GetCustomRequestForCustomerUploadAsync(Guid id) =>
        db.CustomRequests.AsNoTracking().FirstOrDefaultAsync(request => request.Id == id);

    public Task<int> GetCustomRequestImageCountAsync(Guid customRequestId) =>
        db.CustomRequestImages.CountAsync(image => image.CustomRequestId == customRequestId);

    public Task<CustomRequestImage?> GetCustomRequestImageAsync(Guid customRequestId, Guid imageId) =>
        db.CustomRequestImages.AsNoTracking().FirstOrDefaultAsync(
            image => image.CustomRequestId == customRequestId && image.Id == imageId);

    public Task<bool> OrderExistsForCustomRequestAsync(Guid customRequestId) =>
        db.Orders.AnyAsync(order => order.CustomRequestId == customRequestId);

    public Task<PaymentReceipt?> GetPaymentReceiptAsync(Guid orderId) =>
        db.PaymentReceipts.AsNoTracking().FirstOrDefaultAsync(receipt => receipt.OrderId == orderId);

    public async Task<object> GetProductsAsync() =>
        await db.Products
            .OrderBy(product => product.SortOrder).ThenByDescending(product => product.CreatedAt)
            .Select(product => new
            {
                product.Id, product.CategoryId,
                CategoryName = product.Category!.Name,
                product.Name, product.Slug, product.Description, product.Price, product.DepositAmount,
                product.Dimensions, product.Material, product.ProductionTime, product.Colors,
                product.Status, product.IsFeatured, product.SortOrder, product.CreatedAt, product.UpdatedAt,
                Images = product.Images.OrderBy(image => image.SortOrder).Select(image => new
                {
                    image.Id, image.Url, image.PublicId, image.AltText, image.SortOrder
                })
            })
            .ToListAsync();

    public Task<StoreSettings?> GetSettingsForUpdateAsync() =>
        db.StoreSettings.FirstOrDefaultAsync();

    public Task<StoreSettings?> GetSettingsAsync() =>
        db.StoreSettings.AsNoTracking().FirstOrDefaultAsync();

    public Task<Category?> GetCategoryAsync(Guid id) =>
        db.Categories.FirstOrDefaultAsync(category => category.Id == id);

    public Task<bool> CategorySlugExistsAsync(string slug, Guid? excludeId = null) =>
        db.Categories.AnyAsync(category =>
            category.Slug == slug && (excludeId == null || category.Id != excludeId));

    public Task<bool> CategoryHasProductsAsync(Guid categoryId) =>
        db.Products.AnyAsync(product => product.CategoryId == categoryId);

    public Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null) =>
        db.Products.AnyAsync(product =>
            product.Slug == slug && (excludeId == null || product.Id != excludeId));

    public Task<bool> CategoryExistsAsync(Guid categoryId) =>
        db.Categories.AnyAsync(category => category.Id == categoryId);

    public Task<Product?> GetProductAsync(Guid id) =>
        db.Products.FirstOrDefaultAsync(product => product.Id == id);

    public Task<CustomRequest?> GetCustomRequestWithCustomerAsync(Guid id) =>
        db.CustomRequests.Include(request => request.Customer)
            .FirstOrDefaultAsync(request => request.Id == id);

    public void AddCategory(Category category) => db.Categories.Add(category);

    public void RemoveCategory(Category category) => db.Categories.Remove(category);

    public void AddProduct(Product product) => db.Products.Add(product);

    public void AddPayment(Payment payment) => db.Payments.Add(payment);

    public void AddPaymentReceipt(PaymentReceipt receipt) => db.PaymentReceipts.Add(receipt);

    public void AddCustomRequestImage(CustomRequestImage image) => db.CustomRequestImages.Add(image);

    public void AddSettings(StoreSettings settings) => db.StoreSettings.Add(settings);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
