// ClaimTypesConstants.cs

namespace Mams.Core.Constants;

/// <summary>
/// Centralized claim type keys used across the system.
/// Use framework ClaimTypes for standard claims (NameIdentifier, Name, Email, Role).
/// Keep only custom claims here to avoid magic strings.
/// </summary>
public static class ClaimTypesConstants
{
    // Custom claims
    public const string Permission = "permission";
    public const string ActiveState = "ActiveState";
    public const string UserConfirmed = "UserConfirmed";
    public const string SessionId = "SessionId";
}
