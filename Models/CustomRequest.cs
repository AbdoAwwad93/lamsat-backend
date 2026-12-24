namespace LamsatBeauty.Api.Models;

// A customer asking for a design of their own. On acceptance it becomes an Order.
public class CustomRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public CustomRequestStatus Status { get; set; } = CustomRequestStatus.New;

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public string PieceType { get; set; } = string.Empty;   // شنطة، مفرش، لعبة...
    public string Description { get; set; } = string.Empty;
    public string? ReferenceImageUrl { get; set; }          // private, admin only
    public string? ReferenceImagePublicId { get; set; }
    public List<string> Colors { get; set; } = new();
    public string? ColorNote { get; set; }
    public string? Size { get; set; }
    public string? Handle { get; set; }
    public bool? Lining { get; set; }
    public bool? Zipper { get; set; }
    public string? Notes { get; set; }

    // Quote given by the owner.
    public decimal? QuotedPrice { get; set; }
    public decimal? QuotedDepositAmount { get; set; }
    public string? QuotedProductionTime { get; set; }
    public DateTime? QuotedAt { get; set; }

    public string? AdminNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CustomRequestImage> ReferenceImages { get; set; } = new List<CustomRequestImage>();
    public Order? Order { get; set; }
}
