namespace LamsatBeauty.Api.Models;

// One line of an order. Snapshots keep the invoice correct if the design
// is renamed, repriced, or archived later. ProductId is null for custom
// design orders and for lines whose product row was removed.
public class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public string? ProductSlug { get; set; }
    public string ProductName { get; set; } = string.Empty; // snapshot
    public string? Color { get; set; }

    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    // This line's share of the combined order deposit.
    public decimal DepositAmount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
