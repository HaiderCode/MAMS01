// LocationService.cs

using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;
using Mams.Service.Interfaces;

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Mams.Service.Services;
/// <summary>
/// Orchestrates Location operations.
/// Validation is enforced at DTO level and defensively re-validated here.
/// Normalization and persistence are handled in the repository.
/// </summary>

public class LocationService(ILocationRepository repository) : ILocationService
{
    public async Task<LocationReadDto> CreateLocationAsync(ClaimsPrincipal user, LocationCreateDto newDto, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.Create))
            throw new UnauthorizedAccessException("You do not have permission to create a location.");

        if (!ValidationDtoHelper.ValidateDto(newDto, out var results))
            throw new ValidationException(string.Join("; ", results.Select(r => r.ErrorMessage ?? "Invalid")));

        return await repository.AddAsync(newDto, cancellationToken);
    }

    public async Task<bool> DeleteLocationAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.Delete))
            throw new UnauthorizedAccessException("You do not have permission to delete a location.");

        if (id <= 0)
            throw new ArgumentException("The location ID provided is invalid.", nameof(id));

        var deleted = await repository.DeleteAsync(id, cancellationToken);
        return !deleted ? throw new InvalidOperationException("The specified location could not be found.") : true;
    }

    public async Task<List<LocationReadDto>> GetAllLocationsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.View))
            throw new UnauthorizedAccessException("You do not have permission to view locations.");

        var items = await repository.GetAllAsync(cancellationToken);
        return items;
    }

    public async Task<List<LocationReadDto>> GetAllLocationsByDepartmentIdAsync(ClaimsPrincipal user, int departmentId, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.View))
            throw new UnauthorizedAccessException("You do not have permission to view locations.");

        if (departmentId <= 0)
            throw new ArgumentException("The department ID provided is invalid.", nameof(departmentId));

        var items = await repository.GetLocationsByDepartmentIdAsync(departmentId, cancellationToken);
        return items;
    }

    public async Task<LocationReadDto> GetLocationByIdAsync(ClaimsPrincipal user, int id, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.View))
            throw new UnauthorizedAccessException("You do not have permission to view locations.");

        if (id <= 0)
            throw new ArgumentException("The location ID provided is invalid.", nameof(id));

        var item = await repository.GetByIdAsync(id, cancellationToken);

        return item is null ? throw new InvalidOperationException("The specified location could not be found.") : item;
    }

    public async Task<LocationReadDto> UpdateLocationAsync(ClaimsPrincipal user, LocationUpdateDto updatedDto, CancellationToken cancellationToken = default)
    {
        if (!AuthorizationHelper.HasPermission(user, PermissionsConstants.Location.Edit))
            throw new UnauthorizedAccessException("You do not have permission to edit location.");

        if (!ValidationDtoHelper.ValidateDto(updatedDto, out var results))
            throw new ValidationException(string.Join("; ", results.Select(r => r.ErrorMessage ?? "Invalid")));

        var updated = await repository.UpdateAsync(updatedDto, cancellationToken);

        return updated is null ? throw new InvalidOperationException("The specified location could not be found.") : updated;
    }
}
