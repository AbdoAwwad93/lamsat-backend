using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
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

        return await IssueTokensAsync(user, Guid.NewGuid());
    }

    public async Task<LoginDto?> RefreshAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var stored = await _db.RefreshTokens.Include(t => t.AdminUser)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is null || stored.AdminUser is null || !stored.AdminUser.IsActive) return null;

        if (stored.UsedAt is not null || stored.RevokedAt is not null)
        {
            // Reuse of an old token: revoke the whole family.
            var family = await _db.RefreshTokens
                .Where(t => t.FamilyId == stored.FamilyId && t.RevokedAt == null).ToListAsync();
            foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return null;
        }
        if (stored.ExpiresAt <= DateTime.UtcNow) return null;

        stored.UsedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return await IssueTokensAsync(stored.AdminUser, stored.FamilyId);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is null) return;
        var family = await _db.RefreshTokens
            .Where(t => t.FamilyId == stored.FamilyId && t.RevokedAt == null).ToListAsync();
        foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private async Task<LoginDto> IssueTokensAsync(AdminUser user, Guid familyId)
    {
        var accessExpires = DateTime.UtcNow.AddMinutes(30);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var accessToken = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            },
            expires: accessExpires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        _db.RefreshTokens.Add(new RefreshToken
        {
            AdminUserId = user.Id,
            FamilyId = familyId,
            TokenHash = HashToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(14)
        });
        await _db.SaveChangesAsync();

        return new LoginDto(new JwtSecurityTokenHandler().WriteToken(accessToken),
            refreshToken, user.Username, user.Role, accessExpires);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public string HashPassword(AdminUser user, string password) =>
        _hasher.HashPassword(user, password);

    // Creates the first Owner from config (AdminSeed__Username / AdminSeed__Password
    // in .env or real environment variables, never committed). No-op once any admin exists.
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
