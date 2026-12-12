using Mams.Core.Dtos;

using System.Security.Claims;

namespace Mams.Service.Interfaces;

public interface IUserService
{
    Task<UserReadDto> GetUserByIdAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default);
    Task<List<UserReadDto>> GetAllUsersAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
    Task<int> GetActiveUserCountAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
}
