// AuthDto.cs

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

// Standardized authentication result returned by AuthService.
public sealed record AuthResultDto
{
    // True if authentication succeeded.
    public bool Success { get; init; }

    // True if credentials were invalid (email/password mismatch).
    public bool InvalidCredentials { get; init; }

    // True if authenticated but not authorized for the requested resource.
    public bool Unauthorized { get; init; }

    // True if maximum concurrent user sessions limit has been reached.
    public bool MaxUsersReached { get; init; }

    // User details returned on success.
    public UserReadDto? User { get; init; }
}

// Request payload used by the login endpoint and EditForm binding.
public sealed record LoginRequestDto
{
    [Required, EmailAddress, StringLength(100)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(64)]
    public string Password { get; init; } = string.Empty;

    public bool RememberMe { get; init; }
}

public sealed record UserAuthorizationDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string MiddleName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public bool ActiveState { get; init; }
    public bool UserConfirmed { get; init; }

    // Role assigned to the user
    public int RoleId { get; init; } // Fast access to RoleId
    public RoleReadDto Role { get; init; } = null!;

    // Permissions assigned to the user (aggregated from roles)
    public IReadOnlyCollection<PermissionReadDto> RolePermissionsReadDto { get; init; } = [];

    // Direct permissions assigned to the user
    public IReadOnlyCollection<PermissionReadDto> DirectPermissionsReadDto { get; init; } = [];
}

