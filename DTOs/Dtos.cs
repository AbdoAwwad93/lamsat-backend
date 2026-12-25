using System.ComponentModel.DataAnnotations;
using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.DTOs;

public record CategoryDto(Guid Id, string Name, string Slug, int SortOrder);

public record ProductImageDto(Guid Id, string Url, string? AltText, int SortOrder);

public record ProductDto(
    Guid Id, string Name, string Slug, string? Description,
    decimal Price, decimal DepositAmount, decimal BalanceAfterDeposit,
    string? Dimensions, string? Material, string? ProductionTime,
    List<string> Colors, bool IsFeatured, CategoryDto Category,
    List<ProductImageDto> Images);

public record SettingsDto(
    string WhatsappNumber, string WhatsappGroupUrl, string FacebookUrl,
    string? DeliveryText, string? DepositPolicyText,
    decimal DefaultDepositPercentage, decimal DefaultDeliveryFee);

public class CreateOrderItemRequest
{
    [Required] public Guid ProductId { get; set; }
    [Range(1, 20)] public int Quantity { get; set; } = 1;
    [MaxLength(100)] public string? Color { get; set; }
}

public class CreateOrderRequest
{
    // Legacy single-product shape. Either ProductId or a non-empty Items
    // array is required; when both are sent, Items wins.
    public Guid? ProductId { get; set; }
    [MaxLength(20)] public List<CreateOrderItemRequest>? Items { get; set; }
    [Required, MaxLength(150)] public string CustomerName { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string CustomerPhone { get; set; } = string.Empty;
    [MaxLength(100)] public string? City { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [MaxLength(100)] public string? ChosenColor { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}

public class CreateCustomRequestRequest
{
    [Required, MaxLength(150)] public string CustomerName { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string CustomerPhone { get; set; } = string.Empty;
    [MaxLength(100)] public string? City { get; set; }
    [Required, MaxLength(100)] public string PieceType { get; set; } = string.Empty;
    [Required, MaxLength(2000)] public string Description { get; set; } = string.Empty;
    public List<string> Colors { get; set; } = new();
    [MaxLength(500)] public string? ColorNote { get; set; }
    [MaxLength(200)] public string? Size { get; set; }
    [MaxLength(200)] public string? Handle { get; set; }
    public bool? Lining { get; set; }
    public bool? Zipper { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}

public record OrderItemDto(
    Guid? ProductId, string? ProductSlug, string ProductName, string? Color,
    int Quantity, decimal UnitPrice, decimal LineTotal, decimal DepositAmount);

public record InvoiceCustomerDto(string Name, string Phone, string? City, string? Address);

public record PaymentInstructionsDto(
    string WhatsappNumber, string? DepositPolicyText, string? DeliveryText,
    List<string> DepositMethods, List<string> BalanceMethods);

public record OrderInvoiceDto(
    Guid OrderId, string InvoiceNumber, string OrderNumber, DateTime IssuedAt,
    OrderType Type, OrderStatus Status, InvoiceCustomerDto Customer,
    List<OrderItemDto> Items, decimal ItemsTotal, decimal DeliveryFee,
    decimal GrandTotal, decimal DepositDue, decimal DepositPaid,
    decimal BalanceAfterDeposit, decimal AmountPaid, decimal BalanceRemaining,
    PaymentInstructionsDto PaymentInstructions);

public record OrderCreatedDto(Guid Id, string OrderNumber, decimal TotalPrice, decimal DepositAmount,
    decimal DeliveryFee, decimal GrandTotal, decimal BalanceAfterDeposit, OrderStatus Status,
    string UploadToken, List<OrderItemDto> Items, OrderInvoiceDto Invoice);

public record CustomRequestCreatedDto(Guid Id, string UploadToken);

public class LoginRequest
{
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public record LoginDto(string AccessToken, string RefreshToken, string Email, string Role,
    DateTime AccessTokenExpiresAt);

public class RefreshRequest
{
    [Required] public string RefreshToken { get; set; } = string.Empty;
}

public class UpdateOrderStatusRequest
{
    [Required] public OrderStatus Status { get; set; }
    [MaxLength(500)] public string? CancellationReason { get; set; }
}

public class RecordPaymentRequest
{
    [Required] public PaymentKind Kind { get; set; }
    [Required] public PaymentMethod Method { get; set; }
    [Range(0.01, 1000000)] public decimal Amount { get; set; }
    [MaxLength(200)] public string? Reference { get; set; }
    [MaxLength(1000)] public string? AdminNotes { get; set; }
    public bool ConfirmNow { get; set; } = true;
}

public class SaveCategoryRequest
{
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Slug { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SaveProductRequest
{
    [Required] public Guid CategoryId { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Slug { get; set; } = string.Empty;
    [MaxLength(3000)] public string? Description { get; set; }
    [Range(0, 1000000)] public decimal Price { get; set; }
    [Range(0, 1000000)] public decimal? DepositAmount { get; set; }
    [MaxLength(200)] public string? Dimensions { get; set; }
    [MaxLength(200)] public string? Material { get; set; }
    [MaxLength(200)] public string? ProductionTime { get; set; }
    public List<string> Colors { get; set; } = new();
    public DesignStatus Status { get; set; } = DesignStatus.Hidden;
    public bool IsFeatured { get; set; }
    public int SortOrder { get; set; }
}

public class UpdateSettingsRequest
{
    [MaxLength(30)] public string WhatsappNumber { get; set; } = string.Empty;
    [MaxLength(500)] public string WhatsappGroupUrl { get; set; } = string.Empty;
    [MaxLength(500)] public string FacebookUrl { get; set; } = string.Empty;
    [MaxLength(2000)] public string? DeliveryText { get; set; }
    [MaxLength(2000)] public string? DepositPolicyText { get; set; }
    [Range(0, 100)] public decimal DefaultDepositPercentage { get; set; } = 50m;
    [Range(0, 100000)] public decimal DefaultDeliveryFee { get; set; }
}

public class QuoteCustomRequestRequest
{
    [Range(0.01, 1000000)] public decimal Price { get; set; }
    [Range(0, 1000000)] public decimal? DepositAmount { get; set; }
    [MaxLength(200)] public string? ProductionTime { get; set; }
    [MaxLength(1000)] public string? AdminNotes { get; set; }
}

public class UpdateCustomRequestStatusRequest
{
    [Required] public CustomRequestStatus Status { get; set; }
    [MaxLength(1000)] public string? AdminNotes { get; set; }
}
