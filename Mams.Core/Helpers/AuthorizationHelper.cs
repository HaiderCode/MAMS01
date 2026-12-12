// AuthorizationHelper.cs
using Mams.Core.Constants;

using System.Security.Claims;

namespace Mams.Core.Helpers
{
    /// <summary>
    /// Provides reusable authorization checks for roles and permissions.
    /// Enforces ActiveState and UserConfirmed consistently.
    /// </summary>
    public static class AuthorizationHelper
    {
        /// <summary>
        /// Base check: user must be authenticated, active, and confirmed.
        /// </summary>
        private static bool BaseAuthorized(ClaimsPrincipal user) =>
            user?.Identity is { IsAuthenticated: true }
            && user.HasClaim(ClaimTypesConstants.ActiveState, "true")
            && user.HasClaim(ClaimTypesConstants.UserConfirmed, "true");

        /// <summary>
        /// Checks if the user has a specific permission.
        /// </summary>
        public static bool HasPermission(ClaimsPrincipal user, string permission) =>
            BaseAuthorized(user)
            && user.HasClaim(ClaimTypesConstants.Permission, permission.Trim().ToLowerInvariant());

        /// <summary>
        /// Check if the user has a specific role.
        /// </summary>
        public static bool IsInRole(ClaimsPrincipal user, string role) =>
            BaseAuthorized(user)
            && user.IsInRole(role.Trim().ToLowerInvariant());

        /// <summary>
        /// Gets the user ID from claims, or null if not present/invalid.
        /// </summary>
        public static int? GetUserId(ClaimsPrincipal user)
        {
            if (!BaseAuthorized(user))
                return null;

            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out var userId))
            {
                return userId > 0 ? userId : null;
            }
            return null;
        }

        /// <summary>
        /// Gets the user display name from claims, or "Unknown User" if not present.
        /// </summary>
        public static string GetUserName(ClaimsPrincipal user)
        {
            if (!BaseAuthorized(user))
                return "Unknown User";

            return user.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown User";
        }
    }
}
