using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

public class TokenService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _config;
    private readonly UserManager<AdminUser> _users;

    public TokenService(
        IUnitOfWork unitOfWork, IConfiguration config, UserManager<AdminUser> users)
    {
        _unitOfWork = unitOfWork;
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
        _unitOfWork.RefreshTokens.Add(new RefreshToken
        {
            AdminUserId = user.Id,
            FamilyId = familyId,
            TokenHash = HashToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(14)
        });
        await _unitOfWork.RefreshTokens.SaveChangesAsync();

        return new LoginDto(new JwtSecurityTokenHandler().WriteToken(accessToken),
            refreshToken, user.Email, roles.FirstOrDefault() ?? string.Empty, accessExpires);
    }

    public async Task<LoginDto?> RefreshAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var stored = await _unitOfWork.RefreshTokens.GetWithAdminByHashAsync(hash);
        if (stored is null || stored.AdminUser is null || !stored.AdminUser.IsActive) return null;

        if (stored.RevokedAt is not null)
        {
            var family = await _unitOfWork.RefreshTokens.GetActiveFamilyAsync(stored.FamilyId);
            foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
            await _unitOfWork.RefreshTokens.SaveChangesAsync();
            return null;
        }
        if (stored.UsedAt is not null)
        {
            // Grace window: parallel admin requests can race a rotation
            // (the frontend refreshes single-flight, but stragglers on
            // another server isolate may still present the just-rotated
            // token). Within two minutes of rotation that is a race, not
            // theft: issue fresh tokens in the same family instead of
            // revoking the session. Older reuse still revokes the family.
            if (stored.UsedAt.Value < DateTime.UtcNow.AddMinutes(-2))
            {
                var family = await _unitOfWork.RefreshTokens.GetActiveFamilyAsync(stored.FamilyId);
                foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
                await _unitOfWork.RefreshTokens.SaveChangesAsync();
                return null;
            }
            var graceRoles = await _users.GetRolesAsync(stored.AdminUser);
            return await IssueTokensAsync(stored.AdminUser, graceRoles, stored.FamilyId);
        }
        if (stored.ExpiresAt <= DateTime.UtcNow) return null;

        stored.UsedAt = DateTime.UtcNow;
        await _unitOfWork.RefreshTokens.SaveChangesAsync();
        var roles = await _users.GetRolesAsync(stored.AdminUser);
        return await IssueTokensAsync(stored.AdminUser, roles, stored.FamilyId);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = HashToken(refreshToken);
        var stored = await _unitOfWork.RefreshTokens.GetByHashAsync(hash);
        if (stored is null) return;
        var family = await _unitOfWork.RefreshTokens.GetActiveFamilyAsync(stored.FamilyId);
        foreach (var token in family) token.RevokedAt = DateTime.UtcNow;
        await _unitOfWork.RefreshTokens.SaveChangesAsync();
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
