using LamsatBeauty.Api.Models;

namespace LamsatBeauty.Api.Repositories;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);
    Task<RefreshToken?> GetWithAdminByHashAsync(string tokenHash);
    Task<List<RefreshToken>> GetActiveFamilyAsync(Guid familyId);
    Task<RefreshToken?> GetByHashAsync(string tokenHash);
    Task SaveChangesAsync();
}
