using System.Security.Claims;
using Mams.Core.Dtos;

namespace Mams.Service.Interfaces;

public interface ILocationService
{
    Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> SaveDepartmentAsync(ClaimsPrincipal user, DepartmentFormDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> DeleteDepartmentAsync(ClaimsPrincipal user, int departmentId, CancellationToken ct = default);

    Task<List<LocationDto>> GetLocationsAsync(int? departmentId = null, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> SaveLocationAsync(ClaimsPrincipal user, LocationFormDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> DeleteLocationAsync(ClaimsPrincipal user, int locationId, CancellationToken ct = default);
}
