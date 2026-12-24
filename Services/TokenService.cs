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

public class TokenService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly UserManager<AdminUser> _users;

    public TokenService(
        AppDbContext db, IConfiguration config, UserManager<AdminUser> users)
    {
        _db = db;
        _config = config;
        _users = users;
    }

    public async Task<LoginDto> IssueTokensAsync(
        AdminUser user, IList<string> roles, Guid familyId)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            throw new InvalidOperationException("An admin account must have an email address.");

        var accessExpires = DateTime.UtcNow.AddMinutes(30);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Email, user.Email)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var accessToken = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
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
            refreshToken, user.Email, roles.FirstOrDefault() ?? string.Empty, accessExpires);
    }

    public async Task<LoginDto?> RefreshAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var stored = await _db.RefreshTokens.Include(t => t.AdminUser)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is null || stored.AdminUser is null || !stored.AdminUser.IsActive) return null;

        if (stored.UsedAt is not null || stored.RevokedAt is not null)
        {
            var family = await _db.RefreshTokens
                .Where(t => t.FamilyId == stored.FamilyId && t.RevokedAt == null).ToListAsync();
            foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return null;
        }
        if (stored.ExpiresAt <= DateTime.UtcNow) return null;

        stored.UsedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        var roles = await _users.GetRolesAsync(stored.AdminUser);
        return await IssueTokensAsync(stored.AdminUser, roles, stored.FamilyId);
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

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
