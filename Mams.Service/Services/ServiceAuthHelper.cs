using System.Security.Claims;
using Mams.Core.Constants;

namespace Mams.Service.Services;

internal static class ServiceAuthHelper
{
    public static bool IsAuthenticated(ClaimsPrincipal? user) =>
        user?.Identity is { IsAuthenticated: true } &&
        user.HasClaim(ClaimTypesConstants.IsActive, "true") &&
        user.HasClaim(ClaimTypesConstants.IsApproved, "true");

    public static bool HasPermission(ClaimsPrincipal? user, string permission)
    {
        if (!IsAuthenticated(user)) return false;
        if (user!.IsInRole(RolesConstants.Admin)) return true;
        return user.HasClaim(ClaimTypesConstants.Permission, permission);
    }

    public static int? GetUserId(ClaimsPrincipal? user)
    {
        if (!IsAuthenticated(user)) return null;
        var raw = user!.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    public static void EnsurePermission(ClaimsPrincipal? user, string permission)
    {
        if (!HasPermission(user, permission))
            throw new UnauthorizedAccessException($"Permission '{permission}' is required.");
    }
}
