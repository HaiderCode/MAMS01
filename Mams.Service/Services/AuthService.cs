using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data;
using Mams.Service.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Mams.Service.Services;

public sealed class AuthService(
    IDbContextFactory<MamsDbContext> contextFactory,
    IPasswordHasherService passwordHasher,
    IConcurrentSessionService sessionService,
    IHttpContextAccessor httpContextAccessor) : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<AuthResultDto> SignInAsync(
        string email,
        string password,
        bool rememberMe = false,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return new AuthResultDto { InvalidCredentials = true };

        var normalizedEmail = email.Trim().ToUpperInvariant();
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var user = await db.Users
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.EmailNormalized == normalizedEmail, ct);

        if (user is null)
            return new AuthResultDto { InvalidCredentials = true };

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > DateTime.UtcNow)
        {
            var remaining = (int)Math.Ceiling((user.LockoutEndUtc.Value - DateTime.UtcNow).TotalMinutes);
            return new AuthResultDto
            {
                LockedOut = true,
                LockoutMinutesRemaining = Math.Max(1, remaining)
            };
        }

        if (!passwordHasher.VerifyHashedPassword(password, user.PasswordHash))
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= MaxFailedAttempts)
            {
                user.LockoutEndUtc = DateTime.UtcNow.Add(LockoutDuration);
                user.AccessFailedCount = 0;
            }

            await db.SaveChangesAsync(ct);
            return new AuthResultDto { InvalidCredentials = true };
        }

        if (user.AccessFailedCount > 0 || user.LockoutEndUtc.HasValue)
        {
            user.AccessFailedCount = 0;
            user.LockoutEndUtc = null;
            await db.SaveChangesAsync(ct);
        }

        if (!user.IsApproved)
            return new AuthResultDto { PendingApproval = true };

        if (!user.IsActive)
            return new AuthResultDto { AccountInactive = true };

        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HTTP context is unavailable.");

        var existingSessionId = httpContext.User.FindFirstValue(ClaimTypesConstants.SessionId);
        if (!string.IsNullOrWhiteSpace(existingSessionId))
        {
            sessionService.RemoveSession(existingSessionId);
        }

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(rememberMe ? 1440 : 60);
        if (!sessionService.TryRegisterSession(user.Id, user.Email, expiresAt, out var sessionId))
        {
            return new AuthResultDto { MaxUsersReached = true };
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.Name),
            new(ClaimTypesConstants.IsApproved, "true"),
            new(ClaimTypesConstants.IsActive, "true"),
            new(ClaimTypesConstants.SessionId, sessionId)
        };

        var permissions = user.Role.RolePermissions
            .Select(rp => rp.Permission?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var perm in permissions)
        {
            claims.Add(new Claim(ClaimTypesConstants.Permission, perm!));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var props = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = expiresAt
        };

        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
        return new AuthResultDto { Success = true };
    }

    public async Task SignOutAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null) return;

        var sessionId = httpContext.User.FindFirstValue(ClaimTypesConstants.SessionId);
        sessionService.RemoveSession(sessionId);
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public async Task<(bool Success, string? ErrorMessage)> RegisterAsync(RegisterRequestDto dto, CancellationToken ct = default)
    {
        var (validPassword, pwdError) = PasswordPolicyHelper.Validate(dto.Password);
        if (!validPassword)
            return (false, pwdError);

        var normalizedEmail = dto.Email.Trim().ToUpperInvariant();
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        if (await db.Users.AnyAsync(u => u.EmailNormalized == normalizedEmail, ct))
            return (false, "An account with this email already exists.");

        var defaultRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == RolesConstants.User, ct);
        if (defaultRole is null)
            return (false, "System roles are not initialized.");

        db.Users.Add(new UserEntity
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            EmailNormalized = normalizedEmail,
            PasswordHash = passwordHasher.HashPassword(dto.Password),
            JobTitle = string.IsNullOrWhiteSpace(dto.JobTitle) ? null : dto.JobTitle.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim(),
            RoleId = defaultRole.Id,
            IsActive = false,
            IsApproved = false,
            ApprovalStatus = "Pending",
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<UserSummaryDto?> GetCurrentProfileAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        var userId = ServiceAuthHelper.GetUserId(principal);
        if (userId is null) return null;

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId.Value)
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
            .FirstOrDefaultAsync(ct);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateProfileAsync(
        ClaimsPrincipal principal,
        UserProfileUpdateDto dto,
        CancellationToken ct = default)
    {
        var userId = ServiceAuthHelper.GetUserId(principal);
        if (userId is null)
            return (false, "You must be signed in.");

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        if (user is null)
            return (false, "Account not found.");

        user.FullName = dto.FullName.Trim();
        user.JobTitle = string.IsNullOrWhiteSpace(dto.JobTitle) ? null : dto.JobTitle.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(
        ClaimsPrincipal principal,
        ChangePasswordDto dto,
        CancellationToken ct = default)
    {
        var userId = ServiceAuthHelper.GetUserId(principal);
        if (userId is null)
            return (false, "You must be signed in.");

        var (validPassword, pwdError) = PasswordPolicyHelper.Validate(dto.NewPassword);
        if (!validPassword)
            return (false, pwdError);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        if (user is null)
            return (false, "Account not found.");

        if (!passwordHasher.VerifyHashedPassword(dto.CurrentPassword, user.PasswordHash))
            return (false, "Current password is incorrect.");

        user.PasswordHash = passwordHasher.HashPassword(dto.NewPassword);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }
}
