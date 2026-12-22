using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LamsatBeauty.Api.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<AdminUser> _hasher = new();

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginDto?> LoginAsync(LoginRequest request)
    {
        var user = await _db.AdminUsers.FirstOrDefaultAsync(
            u => u.Username == request.Username && u.IsActive);
        if (user is null) return null;
        if (user.LockoutEnd is not null && user.LockoutEnd > DateTime.UtcNow) return null;

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                user.FailedLoginAttempts = 0;
            }
            await _db.SaveChangesAsync();
            return null;
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var expires = DateTime.UtcNow.AddHours(12);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            },
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new LoginDto(new JwtSecurityTokenHandler().WriteToken(token),
            user.Username, user.Role, expires);
    }

    public string HashPassword(AdminUser user, string password) =>
        _hasher.HashPassword(user, password);

    // Creates the first Owner from config (AdminSeed:Username / AdminSeed:Password,
    // set via user secrets or environment, never committed). No-op once any admin exists.
    public async Task SeedOwnerAsync()
    {
        var username = _config["AdminSeed:Username"];
        var password = _config["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return;
        if (await _db.AdminUsers.AnyAsync()) return;

        var owner = new AdminUser { Username = username.Trim(), Role = "Owner" };
        owner.PasswordHash = HashPassword(owner, password);
        _db.AdminUsers.Add(owner);
        await _db.SaveChangesAsync();
    }
}
