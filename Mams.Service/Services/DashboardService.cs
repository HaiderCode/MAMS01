// DashboardService.cs

using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;
using Mams.Service.Interfaces;

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Mams.Service.Services;

/// <summary>
/// Provides business logic for managing dashboard cards with claims-based authorization.
/// Validation is enforced at DTO level and defensively re-validated here.
/// Mapping and normalization are handled in the repository.
/// </summary>
public sealed class DashboardService(IDashboardRepository repository) : IDashboardService
{
    public async Task<DashboardReadDto> GetDashboardCardByIdAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.View))
            throw new UnauthorizedAccessException("Unauthorized");

        if (id <= 0)
            throw new ArgumentException("Invalid Id", nameof(id));

        var card = await repository.GetByIdAsync(id, cancellationToken);
        return card is null ? throw new InvalidOperationException("Not found") : card;
    }

    public async Task<List<DashboardReadDto>> GetDashboardCardsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.View))
            throw new UnauthorizedAccessException("Unauthorized");

        var all = await repository.GetAllAsync(cancellationToken);

        var permissions = user.Claims
                   .Where(c => c.Type == ClaimTypesConstants.Permission)
                   .Select(c => c.Value)
                   .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return [.. all.Where(dc => dc.Enabled && permissions.Contains(dc.OwnerPermission))];
    }

    public async Task<List<DashboardReadDto>> GetDashboardCardsIgnoreStatusAsyncnc(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.View))
            throw new UnauthorizedAccessException("Unauthorized");

        var all = await repository.GetAllAsync(cancellationToken);

        return [.. all];
    }

    public async Task<DashboardReadDto> CreateDashboardCardAsync(ClaimsPrincipal user, DashboardCreateDto newCard, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.Create))
            throw new UnauthorizedAccessException("Unauthorized");

        if (!ValidationDtoHelper.ValidateDto(newCard, out var results))
            throw new ValidationException(string.Join("; ", results.Select(r => r.ErrorMessage ?? "Invalid")));

        return await repository.AddAsync(newCard, cancellationToken);
    }

    public async Task<DashboardReadDto> UpdateDashboardCardAsync(ClaimsPrincipal user, DashboardUpdateDto updatedCard, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.Edit))
            throw new UnauthorizedAccessException("Unauthorized");

        if (!ValidationDtoHelper.ValidateDto(updatedCard, out var results))
            throw new ValidationException(string.Join("; ", results.Select(r => r.ErrorMessage ?? "Invalid")));

        var updated = await repository.UpdateAsync(updatedCard, cancellationToken);
        return updated is null ? throw new InvalidOperationException("Not found") : updated;
    }

    public async Task<bool> DeleteDashboardCardAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Dashboard.Delete))
            throw new UnauthorizedAccessException("Unauthorized");

        if (id <= 0)
            throw new ArgumentException("Invalid Id", nameof(id));

        var deleted = await repository.DeleteAsync(id, cancellationToken);
        return !deleted ? throw new InvalidOperationException("Not found") : true;
    }
}
