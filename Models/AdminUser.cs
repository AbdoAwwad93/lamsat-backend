using Microsoft.AspNetCore.Identity;

namespace LamsatBeauty.Api.Models;

public class AdminUser : IdentityUser<Guid>
{
    public AdminUser() => Id = Guid.NewGuid();

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}
