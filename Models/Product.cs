namespace LamsatBeauty.Api.Models;

// A design executed before and available to be made again on order. No stock quantity.
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Price of making this design. DepositAmount null means: use the store default percentage.
    public decimal Price { get; set; }
    public decimal? DepositAmount { get; set; }

    public string? Dimensions { get; set; }
    public string? Material { get; set; }
    public string? ProductionTime { get; set; } // e.g. "من ٥ لـ ٧ أيام"
    public List<string> Colors { get; set; } = new();

    public DesignStatus Status { get; set; } = DesignStatus.Hidden;
    public bool IsFeatured { get; set; }
    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
}
