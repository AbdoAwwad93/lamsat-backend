namespace LamsatBeauty.Api.Models;

// Manual payments only: Vodafone Cash, InstaPay, cash on delivery (balance), cash.
// A payment counts only after the owner confirms it.
public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public PaymentKind Kind { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }

    public string? Reference { get; set; }        // transfer reference / sender number
    public string? EvidenceImageUrl { get; set; } // private screenshot, admin only
    public string? EvidenceImagePublicId { get; set; }
    public string? AdminNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; set; }
}
