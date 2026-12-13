using System.Security.Claims;
using Mams.Core.Dtos;

namespace Mams.Service.Interfaces;

public interface IAuthService
{
    Task<AuthResultDto> SignInAsync(string email, string password, bool rememberMe = false, CancellationToken ct = default);
    Task SignOutAsync();
    Task<(bool Success, string? ErrorMessage)> RegisterAsync(RegisterRequestDto dto, CancellationToken ct = default);
    Task<UserSummaryDto?> GetCurrentProfileAsync(ClaimsPrincipal principal, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> UpdateProfileAsync(ClaimsPrincipal principal, UserProfileUpdateDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(ClaimsPrincipal principal, ChangePasswordDto dto, CancellationToken ct = default);
}
