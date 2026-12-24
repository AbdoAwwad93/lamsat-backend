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
    public DbSet<CustomRequest> CustomRequests => Set<CustomRequest>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<OrderNumberCounter> OrderNumberCounters => Set<OrderNumberCounter>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Slug).IsUnique();
            e.Property(c => c.Name).HasMaxLength(150);
            e.Property(c => c.Slug).HasMaxLength(150);
        });

        modelBuilder.Entity<Product>(e =>
        {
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
            e.HasIndex(c => c.Phone);
            e.Property(c => c.Name).HasMaxLength(150);
            e.Property(c => c.Phone).HasMaxLength(20);
        });

        modelBuilder.Entity<Order>(e =>
        {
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
        });

        modelBuilder.Entity<CustomRequest>(e =>
        {
            e.HasIndex(r => new { r.Status, r.CreatedAt });
            e.Property(r => r.QuotedPrice).HasPrecision(10, 2);
            e.Property(r => r.QuotedDepositAmount).HasPrecision(10, 2);
            e.HasOne(r => r.Customer).WithMany(c => c.CustomRequests)
                .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasIndex(p => new { p.OrderId, p.CreatedAt });
            e.Property(p => p.Amount).HasPrecision(10, 2);
            e.HasOne(p => p.Order).WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>().Property(p => p.Colors).HasColumnType("text[]");
        modelBuilder.Entity<CustomRequest>().Property(r => r.Colors).HasColumnType("text[]");

        modelBuilder.Entity<StoreSettings>(e =>
        {
            e.HasData(new Models.StoreSettings
            {
                Id = Models.StoreSettings.SingletonId,
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            e.Property(s => s.DefaultDepositPercentage).HasPrecision(5, 2);
            e.Property(s => s.DefaultDeliveryFee).HasPrecision(10, 2);
        });

        modelBuilder.Entity<OrderNumberCounter>(e => e.HasKey(c => c.Year));

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => new { t.AdminUserId, t.FamilyId });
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
