using LamsatBeauty.Api.DTOs;
using LamsatBeauty.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace LamsatBeauty.Api.Services;

public sealed class AuthService(
    UserManager<AdminUser> users,
    SignInManager<AdminUser> signInManager,
    TokenService tokens)
{
    public async Task<(LoginDto? Tokens, bool UpdateFailed)> LoginAsync(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive) return (null, false);

        var result = await signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return (null, false);

        user.LastLoginAt = DateTime.UtcNow;
        var updateResult = await users.UpdateAsync(user);
        if (!updateResult.Succeeded) return (null, true);

        var roles = await users.GetRolesAsync(user);
        var loginTokens = await tokens.IssueTokensAsync(user, roles, Guid.NewGuid());
        return (loginTokens, false);
    }

    public Task<LoginDto?> RefreshAsync(RefreshRequest request) =>
        tokens.RefreshAsync(request.RefreshToken);

    public Task LogoutAsync(RefreshRequest request) =>
        tokens.LogoutAsync(request.RefreshToken);
}
