namespace Mams.Core.Helpers;

/// <summary>
/// Enforces clean baseline password complexity (min 8 chars, upper, lower, digit).
/// </summary>
public static class PasswordPolicyHelper
{
    public static (bool IsValid, string? ErrorMessage) Validate(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return (false, "Password must be at least 8 characters long.");

        if (!password.Any(char.IsUpper))
            return (false, "Password must contain at least one uppercase letter.");

        if (!password.Any(char.IsLower))
            return (false, "Password must contain at least one lowercase letter.");

        if (!password.Any(char.IsDigit))
            return (false, "Password must contain at least one digit.");

        return (true, null);
    }
}
