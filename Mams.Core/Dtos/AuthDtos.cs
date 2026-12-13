using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

public sealed record LoginRequestDto
{
    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; init; } = string.Empty;

    public bool RememberMe { get; init; }
}

public sealed class RegisterRequestDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? JobTitle { get; set; }

    [StringLength(40)]
    public string? PhoneNumber { get; set; }

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed record AuthResultDto
{
    public bool Success { get; init; }
    public bool InvalidCredentials { get; init; }
    public bool PendingApproval { get; init; }
    public bool AccountInactive { get; init; }
    public bool LockedOut { get; init; }
    public int LockoutMinutesRemaining { get; init; }
    public bool MaxUsersReached { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed record UserSummaryDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? JobTitle { get; init; }
    public string? PhoneNumber { get; init; }
    public string RoleName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsApproved { get; init; }
    public string ApprovalStatus { get; init; } = string.Empty;
    public string? RejectionReason { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
}

public sealed class UserProfileUpdateDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? JobTitle { get; set; }

    [StringLength(40)]
    public string? PhoneNumber { get; set; }
}
