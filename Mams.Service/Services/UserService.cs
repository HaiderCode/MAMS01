using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;
using Mams.Service.Interfaces;

using System.Security.Claims;

namespace Mams.Service.Services;

public class UserService(IUserRepository repository) : IUserService
{
    public async Task<List<UserReadDto>> GetAllUsersAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.User.View))
            throw new UnauthorizedAccessException("You do not have permission to view users.");

        return await repository.GetAllAsync(cancellationToken);
    }

    public async Task<UserReadDto> GetUserByIdAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.User.View))
            throw new UnauthorizedAccessException("You do not have permission to view users.");

        if (id <= 0)
            throw new ArgumentException("The user ID provided is invalid.", nameof(id));

        var item = await repository.GetByIdAsync(id, cancellationToken);

        return item is null ? throw new InvalidOperationException("The specified user could not be found.") : item;
    }

    public async Task<int> GetActiveUserCountAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.User.View))
            throw new UnauthorizedAccessException("You do not have permission to view users.");

        return await repository.GetActiveUserCountAsync(cancellationToken);
    }
}
