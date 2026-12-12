// LocationRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

/// <summary>
/// EF Core repository for Location persistence.
/// Normalizes scalar properties before persistence (trim; collapse whitespace-only to null for optional fields).
/// </summary>

public class LocationRepository(IDbContextFactory<MamsDbContext> contextFactory) : ILocationRepository
{
    public async Task<LocationReadDto> AddAsync(LocationCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Uniqueness check before adding
        await UniquenessHelper.EnsureUniqueAsync(
            db.Locations,
            l => l.Building == FormatTextHelper.NormalizeRequired(dto.Building)
                 && l.Wing == FormatTextHelper.NormalizeOptional(dto.Wing)
                 && l.Block == FormatTextHelper.NormalizeOptional(dto.Block)
                 && l.Floor == FormatTextHelper.NormalizeRequired(dto.Floor)
                 && l.Room == FormatTextHelper.NormalizeRequired(dto.Room),
            "A location with the same Building, Wing, Block, Floor, and Room already exists.",
            cancellationToken);


        var entity = MapToEntity(dto);
        await db.Locations.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Locations.FindAsync([id], cancellationToken);
        if (entity is null) return false;
        db.Locations.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<LocationReadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.Locations
            .AsNoTracking()
            .OrderBy(d => d.Building)
             .ThenBy(d => d.Wing ?? string.Empty)
            .ThenBy(d => d.Block ?? string.Empty)
            .ThenBy(d => d.Floor)
            .ThenBy(d => d.Room)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(MapToDto)];
    }

    public async Task<LocationReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Locations
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.Id == id, cancellationToken);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<List<LocationReadDto>> GetLocationsByDepartmentIdAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.Locations
            .AsNoTracking()
            .Where(d => d.DepartmentEntityId == departmentId)
            .ToListAsync(cancellationToken);
        return [.. entities.Select(MapToDto)];

    }

    public async Task<LocationReadDto?> UpdateAsync(LocationUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Locations.FindAsync([dto.Id], cancellationToken);
        if (existing is null) return null;

        // Uniqueness check (exclude the current record by Id)
        await UniquenessHelper.EnsureUniqueAsync(
            db.Locations,
            l => l.Id != dto.Id
                 && l.Building == FormatTextHelper.NormalizeRequired(dto.Building)
                 && l.Wing == FormatTextHelper.NormalizeOptional(dto.Wing)
                 && l.Block == FormatTextHelper.NormalizeOptional(dto.Block)
                 && l.Floor == FormatTextHelper.NormalizeRequired(dto.Floor)
                 && l.Room == FormatTextHelper.NormalizeRequired(dto.Room),
            "Another location with the same Building, Wing, Block, Floor, and Room already exists.",
            cancellationToken);

        // Apply updates
        existing.Building = FormatTextHelper.NormalizeRequired(dto.Building);
        existing.Wing = FormatTextHelper.NormalizeOptional(dto.Wing);
        existing.Block = FormatTextHelper.NormalizeOptional(dto.Block);
        existing.Floor = FormatTextHelper.NormalizeRequired(dto.Floor);
        existing.Room = FormatTextHelper.NormalizeRequired(dto.Room);
        existing.DepartmentEntityId = dto.DepartmentId;

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }


    private static LocationReadDto MapToDto(LocationEntity entity) => new()
    {
        Id = entity.Id,
        Building = FormatTextHelper.ToTitleCase(entity.Building),
        Wing = FormatTextHelper.ToTitleCaseOptional(entity.Wing),
        Block = FormatTextHelper.ToTitleCaseOptional(entity.Block),
        Floor = FormatTextHelper.ToTitleCase(entity.Floor),
        Room = FormatTextHelper.ToTitleCase(entity.Room),
        DepartmentId = entity.DepartmentEntityId,
    };

    private static LocationEntity MapToEntity(LocationBaseDto dto)
    {
        var entity = new LocationEntity
        {
            Building = FormatTextHelper.NormalizeRequired(dto.Building),
            Wing = FormatTextHelper.NormalizeOptional(dto.Wing),
            Block = FormatTextHelper.NormalizeOptional(dto.Block),
            Floor = FormatTextHelper.NormalizeRequired(dto.Floor),
            Room = FormatTextHelper.NormalizeRequired(dto.Room),
            DepartmentEntityId = dto.DepartmentId ?? null,
        };
        return entity;
    }


}
