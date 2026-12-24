namespace LamsatBeauty.Api.Models;

public class CustomRequestImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomRequestId { get; set; }
    public CustomRequest? CustomRequest { get; set; }
    public string PublicId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
