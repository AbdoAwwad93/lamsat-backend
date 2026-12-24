using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class AdminRepository(AppDbContext db) : IAdminRepository
{
    public Task<bool> HasUsersAsync() => db.Users.AnyAsync();

    public async Task<object> GetOrdersAsync(OrderStatus? status) =>
        await db.Orders
            .Where(order => status == null || order.Status == status)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new
            {
                order.Id, order.OrderNumber, order.Type, order.Status, order.ItemDescription, order.ChosenColor,
                order.TotalPrice, order.DepositAmount, order.DeliveryFee,
                GrandTotal = order.TotalPrice + order.DeliveryFee,
                BalanceAfterDeposit = order.TotalPrice + order.DeliveryFee - order.DepositAmount,
                OutstandingAmount = order.TotalPrice + order.DeliveryFee - order.Payments
                    .Where(payment => payment.Status == PaymentStatus.Confirmed &&
                                      payment.Kind != PaymentKind.Refund)
                    .Sum(payment => payment.Amount),
                CustomerName = order.Customer!.Name, CustomerPhone = order.Customer.Phone,
                order.DeliveryCity, order.DeliveryAddress, order.CustomerNotes, order.AdminNotes,
                order.CreatedAt, order.DepositConfirmedAt,
                Payments = order.Payments.OrderBy(payment => payment.CreatedAt).Select(payment => new
                {
                    payment.Id, payment.Kind, payment.Method, payment.Status, payment.Amount,
                    payment.Reference, payment.CreatedAt, payment.ConfirmedAt
                })
            })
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

    public async Task<object> GetCustomRequestsAsync(CustomRequestStatus? status) =>
        await db.CustomRequests
            .Where(request => status == null || request.Status == status)
            .OrderByDescending(request => request.CreatedAt)
            .Select(request => new
            {
                request.Id, request.Status, request.PieceType, request.Description, request.Colors,
                request.ColorNote, request.Size, request.Handle, request.Lining, request.Zipper,
                request.Notes, request.ReferenceImageUrl, request.QuotedPrice,
                request.QuotedDepositAmount, request.QuotedProductionTime, request.AdminNotes,
                CustomerName = request.Customer!.Name, CustomerPhone = request.Customer.Phone,
                request.CreatedAt
            })
            .ToListAsync();

    public Task<CustomRequest?> GetCustomRequestAsync(Guid id) =>
        db.CustomRequests.FirstOrDefaultAsync(request => request.Id == id);

    public Task<bool> OrderExistsForCustomRequestAsync(Guid customRequestId) =>
        db.Orders.AnyAsync(order => order.CustomRequestId == customRequestId);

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

    public void AddSettings(StoreSettings settings) => db.StoreSettings.Add(settings);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
