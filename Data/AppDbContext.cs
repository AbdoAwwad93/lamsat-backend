using LamsatBeauty.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Data;

public class AppDbContext : IdentityDbContext<AdminUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CustomRequest> CustomRequests => Set<CustomRequest>();
    public DbSet<CustomRequestImage> CustomRequestImages => Set<CustomRequestImage>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<OrderNumberCounter> OrderNumberCounters => Set<OrderNumberCounter>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable(t => t.HasCheckConstraint(
                "CK_Categories_SlugCanonical", "\"Slug\" <> '' AND \"Slug\" = lower(\"Slug\")"));
            e.HasIndex(c => c.Slug).IsUnique();
            e.Property(c => c.Name).HasMaxLength(150);
            e.Property(c => c.Slug).HasMaxLength(150);
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Products_SlugCanonical", "\"Slug\" <> '' AND \"Slug\" = lower(\"Slug\")");
                t.HasCheckConstraint(
                    "CK_Products_PriceRange", "\"Price\" >= 0 AND \"Price\" <= 1000000");
                t.HasCheckConstraint(
                    "CK_Products_DepositRange",
                    "\"DepositAmount\" IS NULL OR (\"DepositAmount\" >= 0 AND \"DepositAmount\" <= \"Price\")");
                t.HasCheckConstraint("CK_Products_Status", "\"Status\" IN (1, 2, 3)");
            });
            e.HasIndex(p => p.Slug).IsUnique();
            e.HasIndex(p => new { p.Status, p.CreatedAt });
            e.Property(p => p.Name).HasMaxLength(200);
            e.Property(p => p.Slug).HasMaxLength(200);
            e.Property(p => p.Price).HasPrecision(10, 2);
            e.Property(p => p.DepositAmount).HasPrecision(10, 2);
            e.HasOne(p => p.Category).WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductImage>(e =>
        {
            e.HasOne(i => i.Product).WithMany(p => p.Images)
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable(t => t.HasCheckConstraint(
                "CK_Customers_PhoneFormat", "\"Phone\" ~ '^01[0125][0-9]{8}$'"));
            e.HasIndex(c => c.Phone).IsUnique();
            e.Property(c => c.Name).HasMaxLength(150);
            e.Property(c => c.Phone).HasMaxLength(20);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Orders_Amounts",
                    "\"TotalPrice\" BETWEEN 0 AND 10000000 AND \"DepositAmount\" BETWEEN 0 AND \"TotalPrice\" AND \"DeliveryFee\" BETWEEN 0 AND 100000");
                t.HasCheckConstraint("CK_Orders_Type", "\"Type\" IN (1, 2)");
                t.HasCheckConstraint("CK_Orders_Status", "\"Status\" IN (1, 2, 3, 4, 5, 6)");
            });
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.HasIndex(o => new { o.Status, o.CreatedAt });
            e.Property(o => o.TotalPrice).HasPrecision(10, 2);
            e.Property(o => o.DepositAmount).HasPrecision(10, 2);
            e.Property(o => o.DeliveryFee).HasPrecision(10, 2);
            e.Ignore(o => o.GrandTotal);
            e.Ignore(o => o.BalanceAfterDeposit);
            e.HasOne(o => o.Customer).WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Product).WithMany()
                .HasForeignKey(o => o.ProductId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(o => o.CustomRequest).WithOne(r => r.Order)
                .HasForeignKey<Order>(o => o.CustomRequestId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(o => o.PaymentReceipt).WithOne(receipt => receipt.Order)
                .HasForeignKey<PaymentReceipt>(receipt => receipt.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_OrderItems_Quantity", "\"Quantity\" BETWEEN 1 AND 20");
                t.HasCheckConstraint(
                    "CK_OrderItems_Amounts",
                    "\"UnitPrice\" BETWEEN 0 AND 1000000 AND \"LineTotal\" BETWEEN 0 AND 10000000 AND \"DepositAmount\" BETWEEN 0 AND \"LineTotal\"");
            });
            e.HasIndex(i => i.OrderId);
            e.Property(i => i.ProductName).HasMaxLength(500);
            e.Property(i => i.ProductSlug).HasMaxLength(200);
            e.Property(i => i.Color).HasMaxLength(100);
            e.Property(i => i.UnitPrice).HasPrecision(10, 2);
            e.Property(i => i.LineTotal).HasPrecision(10, 2);
            e.Property(i => i.DepositAmount).HasPrecision(10, 2);
            e.HasOne(i => i.Order).WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Product).WithMany()
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CustomRequest>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CustomRequests_Status", "\"Status\" IN (1, 2, 3, 4, 5, 6)");
                t.HasCheckConstraint(
                    "CK_CustomRequests_QuoteAmounts",
                    "(\"QuotedPrice\" IS NULL OR \"QuotedPrice\" BETWEEN 0.01 AND 1000000) AND " +
                    "(\"QuotedDepositAmount\" IS NULL OR (\"QuotedPrice\" IS NOT NULL AND " +
                    "(\"QuotedDepositAmount\" BETWEEN 0 AND 1000000 AND \"QuotedDepositAmount\" <= \"QuotedPrice\")))");
            });
            e.HasIndex(r => new { r.Status, r.CreatedAt });
            e.Property(r => r.QuotedPrice).HasPrecision(10, 2);
            e.Property(r => r.QuotedDepositAmount).HasPrecision(10, 2);
            e.HasOne(r => r.Customer).WithMany(c => c.CustomRequests)
                .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "\"Amount\" BETWEEN 0.01 AND 1000000");
                t.HasCheckConstraint("CK_Payments_Kind", "\"Kind\" IN (1, 2, 3)");
                t.HasCheckConstraint("CK_Payments_Method", "\"Method\" IN (1, 2, 3, 4)");
                t.HasCheckConstraint("CK_Payments_Status", "\"Status\" IN (1, 2, 3)");
            });
            e.HasIndex(p => new { p.OrderId, p.CreatedAt });
            e.Property(p => p.Amount).HasPrecision(10, 2);
            e.HasOne(p => p.Order).WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentReceipt>(e =>
        {
            e.Property(receipt => receipt.PublicId).IsRequired();
        });

        modelBuilder.Entity<CustomRequestImage>(e =>
        {
            e.HasIndex(image => new { image.CustomRequestId, image.CreatedAt });
            e.Property(image => image.PublicId).IsRequired();
            e.HasOne(image => image.CustomRequest).WithMany(request => request.ReferenceImages)
                .HasForeignKey(image => image.CustomRequestId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>().Property(p => p.Colors).HasColumnType("text[]");
        modelBuilder.Entity<CustomRequest>().Property(r => r.Colors).HasColumnType("text[]");

        modelBuilder.Entity<StoreSettings>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_StoreSettings_SingletonId",
                    "\"Id\" = '11111111-1111-1111-1111-111111111111'");
                t.HasCheckConstraint(
                    "CK_StoreSettings_DepositPercentage", "\"DefaultDepositPercentage\" BETWEEN 0 AND 100");
                t.HasCheckConstraint(
                    "CK_StoreSettings_DeliveryFee", "\"DefaultDeliveryFee\" BETWEEN 0 AND 100000");
            });
            e.HasData(new Models.StoreSettings
            {
                Id = Models.StoreSettings.SingletonId,
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            e.Property(s => s.DefaultDepositPercentage).HasPrecision(5, 2);
            e.Property(s => s.DefaultDeliveryFee).HasPrecision(10, 2);
        });

        modelBuilder.Entity<OrderNumberCounter>(e =>
        {
            e.HasKey(counter => counter.Year);
            e.ToTable(t => t.HasCheckConstraint(
                "CK_OrderNumberCounters_Values",
                "\"Year\" BETWEEN 1 AND 9999 AND \"LastNumber\" >= 0"));
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable(t => t.HasCheckConstraint(
                "CK_RefreshTokens_Expiry", "\"ExpiresAt\" > \"CreatedAt\""));
            e.Property(t => t.TokenHash).HasMaxLength(64);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => new { t.AdminUserId, t.FamilyId });
            e.HasIndex(t => new { t.FamilyId, t.RevokedAt });
            e.HasOne(t => t.AdminUser).WithMany()
                .HasForeignKey(t => t.AdminUserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminUser>(e =>
        {
            e.HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName("EmailIndex");
            e.Property(u => u.Email).HasMaxLength(254);
            e.Property(u => u.NormalizedEmail).HasMaxLength(254);
        });
    }
}
