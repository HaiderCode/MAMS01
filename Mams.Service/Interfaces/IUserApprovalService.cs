using System.Security.Claims;
using Mams.Core.Dtos;

namespace Mams.Service.Interfaces;

public interface IUserApprovalService
{
    int MaxActiveUsers { get; }
    Task<int> GetActiveUserCountAsync(CancellationToken ct = default);
    Task<List<UserSummaryDto>> GetAllUsersAsync(ClaimsPrincipal user, CancellationToken ct = default);
    Task<List<UserSummaryDto>> GetTechniciansAndStaffAsync(CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ApproveUserAsync(ClaimsPrincipal admin, int userId, string roleName, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> RejectUserAsync(ClaimsPrincipal admin, int userId, string? reason, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ToggleActiveAsync(ClaimsPrincipal admin, int userId, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ChangeRoleAsync(ClaimsPrincipal admin, int userId, string roleName, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ResetPasswordAsync(ClaimsPrincipal admin, int userId, string newPassword, CancellationToken ct = default);
}
