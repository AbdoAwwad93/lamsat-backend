namespace LamsatBeauty.Api.Models;

// Created from orders and custom requests (guest checkout, no customer accounts).
public class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty; // normalized Egyptian mobile, used for dedup
    public string? City { get; set; }
    public string? Address { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<CustomRequest> CustomRequests { get; set; } = new List<CustomRequest>();
}
