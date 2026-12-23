namespace LamsatBeauty.Api.Models;

// Single row, edited from the admin dashboard.
public class StoreSettings
{
    public static readonly Guid SingletonId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public Guid Id { get; set; } = SingletonId;
    public string WhatsappNumber { get; set; } = string.Empty;
    public string WhatsappGroupUrl { get; set; } = string.Empty;
    public string FacebookUrl { get; set; } = string.Empty;
    public string? DeliveryText { get; set; }
    public string? DepositPolicyText { get; set; }

    // Adopted defaults, changeable from the dashboard.
    public decimal DefaultDepositPercentage { get; set; } = 50m;
    public decimal DefaultDeliveryFee { get; set; } = 0m;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
