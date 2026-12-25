namespace LamsatBeauty.Api.Models;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = string.Empty; // e.g. LB-2026-0001
    public OrderType Type { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.PendingConfirmation;

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // Set for catalog orders. Snapshots below keep history correct if the design changes later.
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid? CustomRequestId { get; set; }
    public CustomRequest? CustomRequest { get; set; }

    public string ItemDescription { get; set; } = string.Empty; // snapshot
    public string? ChosenColor { get; set; }
    public string? CustomerNotes { get; set; }

    // Money snapshot at order time (EGP).
    public decimal TotalPrice { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal => TotalPrice + DeliveryFee;
    public decimal BalanceAfterDeposit => GrandTotal - DepositAmount;

    // Delivery snapshot.
    public string? DeliveryCity { get; set; }
    public string? DeliveryAddress { get; set; }

    public string? AdminNotes { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? DepositConfirmedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public PaymentReceipt? PaymentReceipt { get; set; }
}
