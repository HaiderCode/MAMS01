using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Data;
using Mams.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Mams.Service.Services;

public sealed class LocationService(IDbContextFactory<MamsDbContext> contextFactory) : ILocationService
{
    public async Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        return await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Code = d.Code,
                RepresentativeName = d.RepresentativeName,
                RepresentativePhone = d.RepresentativePhone,
                Description = d.Description,
                LocationCount = d.Locations.Count
            })
            .ToListAsync(ct);
    }

    public async Task<(bool Success, string? ErrorMessage)> SaveDepartmentAsync(
        ClaimsPrincipal user,
        DepartmentFormDto dto,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Locations.Manage);

        var name = dto.Name.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        if (await db.Departments.AnyAsync(d => d.Id != dto.Id && d.Name == name, ct))
            return (false, $"Department '{name}' already exists.");

        if (await db.Departments.AnyAsync(d => d.Id != dto.Id && d.Code == code, ct))
            return (false, $"Department code '{code}' already exists.");

        if (dto.Id == 0)
        {
            db.Departments.Add(new DepartmentEntity
            {
                Name = name,
                Code = code,
                RepresentativeName = string.IsNullOrWhiteSpace(dto.RepresentativeName) ? null : dto.RepresentativeName.Trim(),
                RepresentativePhone = string.IsNullOrWhiteSpace(dto.RepresentativePhone) ? null : dto.RepresentativePhone.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            var entity = await db.Departments.FirstOrDefaultAsync(d => d.Id == dto.Id, ct);
            if (entity is null) return (false, "Department not found.");

            entity.Name = name;
            entity.Code = code;
            entity.RepresentativeName = string.IsNullOrWhiteSpace(dto.RepresentativeName) ? null : dto.RepresentativeName.Trim();
            entity.RepresentativePhone = string.IsNullOrWhiteSpace(dto.RepresentativePhone) ? null : dto.RepresentativePhone.Trim();
            entity.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        }

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteDepartmentAsync(
        ClaimsPrincipal user,
        int departmentId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Locations.Manage);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var entity = await db.Departments.Include(d => d.Locations).FirstOrDefaultAsync(d => d.Id == departmentId, ct);
        if (entity is null) return (false, "Department not found.");

        if (entity.Locations.Count > 0)
            return (false, $"Cannot delete '{entity.Name}' because it still has {entity.Locations.Count} physical location(s).");

        db.Departments.Remove(entity);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<List<LocationDto>> GetLocationsAsync(int? departmentId = null, CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var query = db.Locations.AsNoTracking();

        if (departmentId is > 0)
            query = query.Where(l => l.DepartmentId == departmentId.Value);

        return await query
            .OrderBy(l => l.Department!.Name)
            .ThenBy(l => l.Building)
            .ThenBy(l => l.Floor)
            .ThenBy(l => l.Room)
            .Select(l => new LocationDto
            {
                Id = l.Id,
                DepartmentId = l.DepartmentId,
                DepartmentName = l.Department!.Name,
                DepartmentCode = l.Department.Code,
                Building = l.Building,
                Floor = l.Floor,
                Room = l.Room,
                Notes = l.Notes,
                AssetCount = l.Assets.Count
            })
            .ToListAsync(ct);
    }

    public async Task<(bool Success, string? ErrorMessage)> SaveLocationAsync(
        ClaimsPrincipal user,
        LocationFormDto dto,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Locations.Manage);

        var building = dto.Building.Trim();
        var floor = dto.Floor.Trim();
        var room = dto.Room.Trim();

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        if (!await db.Departments.AnyAsync(d => d.Id == dto.DepartmentId, ct))
            return (false, "Selected department does not exist.");

        var duplicate = await db.Locations.AnyAsync(l =>
            l.Id != dto.Id &&
            l.DepartmentId == dto.DepartmentId &&
            l.Building == building &&
            l.Floor == floor &&
            l.Room == room, ct);

        if (duplicate)
            return (false, "This exact Building / Floor / Room already exists in the selected department.");

        if (dto.Id == 0)
        {
            db.Locations.Add(new LocationEntity
            {
                DepartmentId = dto.DepartmentId,
                Building = building,
                Floor = floor,
                Room = room,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            });
        }
        else
        {
            var entity = await db.Locations.FirstOrDefaultAsync(l => l.Id == dto.Id, ct);
            if (entity is null) return (false, "Location not found.");

            entity.DepartmentId = dto.DepartmentId;
            entity.Building = building;
            entity.Floor = floor;
            entity.Room = room;
            entity.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        }

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteLocationAsync(
        ClaimsPrincipal user,
        int locationId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Locations.Manage);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var entity = await db.Locations.Include(l => l.Assets).FirstOrDefaultAsync(l => l.Id == locationId, ct);
        if (entity is null) return (false, "Location not found.");

        if (entity.Assets.Count > 0)
            return (false, $"Cannot delete location because {entity.Assets.Count} medical asset(s) are assigned to it.");

        db.Locations.Remove(entity);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }
}
