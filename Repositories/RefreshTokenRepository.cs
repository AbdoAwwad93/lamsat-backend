using LamsatBeauty.Api.Data;
using LamsatBeauty.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LamsatBeauty.Api.Repositories;

public sealed class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public void Add(RefreshToken refreshToken) => db.RefreshTokens.Add(refreshToken);

    public Task<RefreshToken?> GetWithAdminByHashAsync(string tokenHash) =>
        db.RefreshTokens.Include(token => token.AdminUser)
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

    public Task<List<RefreshToken>> GetActiveFamilyAsync(Guid familyId) =>
        db.RefreshTokens
            .Where(token => token.FamilyId == familyId && token.RevokedAt == null)
            .ToListAsync();

    public Task<RefreshToken?> GetByHashAsync(string tokenHash) =>
        db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
