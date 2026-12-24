using LamsatBeauty.Api.Models;
using Microsoft.AspNetCore.Identity;
using LamsatBeauty.Api.Repositories;

namespace LamsatBeauty.Api.Services;

public class AdminUserSeeder
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AdminUser> _users;
    private readonly RoleManager<IdentityRole<Guid>> _roles;
    private readonly IConfiguration _config;

    public AdminUserSeeder(
        IUnitOfWork unitOfWork,
        UserManager<AdminUser> users,
        RoleManager<IdentityRole<Guid>> roles,
        IConfiguration config)
    {
        _unitOfWork = unitOfWork;
        _users = users;
        _roles = roles;
        _config = config;
    }

    public async Task SeedOwnerAsync()
    {
        var email = _config["AdminSeed:Email"];
        var password = _config["AdminSeed:Password"];
        if (await _unitOfWork.Admin.HasUsersAsync()) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "AdminSeed:Email and AdminSeed:Password are required until an admin account exists.");

        email = email.Trim().ToLowerInvariant();
        if (email.Length > 254)
            throw new InvalidOperationException("AdminSeed:Email must not exceed 254 characters.");

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var role = await _roles.FindByNameAsync("Owner");
            if (role is null)
            {
                var roleResult = await _roles.CreateAsync(new IdentityRole<Guid>("Owner"));
                EnsureSucceeded(roleResult, "create the Owner role");
            }

            var owner = new AdminUser
            {
                UserName = email,
                Email = email,
                IsActive = true
            };
            var createResult = await _users.CreateAsync(owner, password);
            EnsureSucceeded(createResult, "create the initial Owner");

            var assignmentResult = await _users.AddToRoleAsync(owner, "Owner");
            EnsureSucceeded(assignmentResult, "assign the Owner role");
            return true;
        });
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded) return;
        var errors = string.Join(", ", result.Errors.Select(error => error.Code));
        throw new InvalidOperationException($"Unable to {operation}: {errors}");
    }
}
