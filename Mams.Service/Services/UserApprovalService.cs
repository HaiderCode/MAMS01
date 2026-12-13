using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Helpers;
using Mams.Data;
using Mams.Service.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Mams.Service.Services;

public sealed class UserApprovalService(
    IDbContextFactory<MamsDbContext> contextFactory,
    IPasswordHasherService passwordHasher,
    IConfiguration configuration) : IUserApprovalService
{
    public int MaxActiveUsers { get; } = Math.Clamp(
        configuration.GetValue<int?>("MamsSettings:MaxActiveUsers") ?? MamsLimitsConstants.DefaultMaxActiveUsers,
        1,
        MamsLimitsConstants.DefaultMaxActiveUsers);

    public async Task<int> GetActiveUserCountAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Users.CountAsync(u => u.IsActive && u.IsApproved, ct);
    }

    public async Task<List<UserSummaryDto>> GetAllUsersAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Users.View);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .OrderBy(u => u.ApprovalStatus == "Pending" ? 0 : 1)
            .ThenBy(u => u.FullName)
            .Select(u => new UserSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                JobTitle = u.JobTitle,
                PhoneNumber = u.PhoneNumber,
                RoleName = u.Role.Name,
                IsActive = u.IsActive,
                IsApproved = u.IsApproved,
                ApprovalStatus = u.ApprovalStatus,
                RejectionReason = u.RejectionReason,
                CreatedAtUtc = u.CreatedAtUtc,
                ApprovedAtUtc = u.ApprovedAtUtc
            })
            .ToListAsync(ct);
    }

    public async Task<List<UserSummaryDto>> GetTechniciansAndStaffAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Where(u => u.IsActive && u.IsApproved)
            .OrderBy(u => u.FullName)
            .Select(u => new UserSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                JobTitle = u.JobTitle,
                RoleName = u.Role.Name,
                IsActive = u.IsActive,
                IsApproved = u.IsApproved,
                ApprovalStatus = u.ApprovalStatus,
                CreatedAtUtc = u.CreatedAtUtc
            })
            .ToListAsync(ct);
    }

    public async Task<(bool Success, string? ErrorMessage)> ApproveUserAsync(
        ClaimsPrincipal admin,
        int userId,
        string roleName,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(admin, PermissionsConstants.Users.Approve);
        var adminId = ServiceAuthHelper.GetUserId(admin);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var target = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (target is null) return (false, "User not found.");

        if (!(target.IsActive && target.IsApproved))
        {
            var activeCount = await db.Users.CountAsync(u => u.IsActive && u.IsApproved, ct);
            if (activeCount >= MaxActiveUsers)
                return (false, $"Maximum license limit of {MaxActiveUsers} active users reached. Deactivate another user first.");
        }

        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct);
        if (role is null) return (false, "Selected role does not exist.");

        target.RoleId = role.Id;
        target.IsApproved = true;
        target.IsActive = true;
        target.ApprovalStatus = "Approved";
        target.RejectionReason = null;
        target.ApprovedAtUtc = DateTime.UtcNow;
        target.ApprovedByUserId = adminId;

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> RejectUserAsync(
        ClaimsPrincipal admin,
        int userId,
        string? reason,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(admin, PermissionsConstants.Users.Approve);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var target = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (target is null) return (false, "User not found.");

        target.IsApproved = false;
        target.IsActive = false;
        target.ApprovalStatus = "Rejected";
        target.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Rejected by administrator." : reason.Trim();

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ToggleActiveAsync(
        ClaimsPrincipal admin,
        int userId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(admin, PermissionsConstants.Users.Manage);
        var currentAdminId = ServiceAuthHelper.GetUserId(admin);
        if (currentAdminId == userId)
            return (false, "You cannot deactivate your own account.");

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var target = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (target is null) return (false, "User not found.");

        if (target.IsActive)
        {
            if (string.Equals(target.Role.Name, RolesConstants.Admin, StringComparison.OrdinalIgnoreCase))
            {
                var otherAdmins = await db.Users.CountAsync(
                    u => u.Id != userId && u.IsActive && u.IsApproved && u.Role.Name == RolesConstants.Admin,
                    ct);
                if (otherAdmins == 0)
                    return (false, "Cannot deactivate the last active administrator.");
            }
            target.IsActive = false;
        }
        else
        {
            if (!target.IsApproved)
                return (false, "Approve the user before activating.");

            var activeCount = await db.Users.CountAsync(u => u.IsActive && u.IsApproved, ct);
            if (activeCount >= MaxActiveUsers)
                return (false, $"Maximum license limit of {MaxActiveUsers} active users reached.");

            target.IsActive = true;
        }

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ChangeRoleAsync(
        ClaimsPrincipal admin,
        int userId,
        string roleName,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(admin, PermissionsConstants.Users.Manage);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var target = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (target is null) return (false, "User not found.");

        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct);
        if (role is null) return (false, "Role not found.");

        if (string.Equals(target.Role.Name, RolesConstants.Admin, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(role.Name, RolesConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var otherAdmins = await db.Users.CountAsync(
                u => u.Id != userId && u.IsActive && u.IsApproved && u.Role.Name == RolesConstants.Admin,
                ct);
            if (otherAdmins == 0)
                return (false, "Cannot remove Admin role from the last active administrator.");
        }

        target.RoleId = role.Id;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ResetPasswordAsync(
        ClaimsPrincipal admin,
        int userId,
        string newPassword,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(admin, PermissionsConstants.Users.Manage);

        var (valid, err) = PasswordPolicyHelper.Validate(newPassword);
        if (!valid) return (false, err);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var target = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (target is null) return (false, "User not found.");

        target.PasswordHash = passwordHasher.HashPassword(newPassword);
        target.AccessFailedCount = 0;
        target.LockoutEndUtc = null;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }
}
