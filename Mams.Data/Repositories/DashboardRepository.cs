// DashboardRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;


using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

/// <summary>
/// EF Core repository for dashboard persistence.
/// Handles mapping between Entity and DTO.
/// Normalizes scalar properties before persistence (trim + lowercase for governed fields).
/// </summary>
public class DashboardRepository(IDbContextFactory<MamsDbContext> contextFactory) : IDashboardRepository
{
    public async Task<DashboardReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Dashboards
              .AsNoTracking()
              .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<List<DashboardReadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        List<DashboardEntity> entities = await db.Dashboards
            .AsNoTracking()
            .OrderBy(d => d.Category)
            .ThenBy(d => d.DisplayOrder)
            .ThenBy(d => d.Label)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(MapToDto)];
    }

    public async Task<DashboardReadDto> AddAsync(DashboardCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Uniqueness check
        await UniquenessHelper.EnsureUniqueAsync(
            db.Dashboards,
            d => d.Category == FormatTextHelper.NormalizeRequired(dto.Category)
                 && d.Label == FormatTextHelper.NormalizeRequired(dto.Label)
                 && d.Action == FormatTextHelper.NormalizeRequired(dto.Action)
                 && d.OwnerPermission == FormatTextHelper.NormalizeRequired(dto.OwnerPermission),
            "A same dashboard already exists.",
            cancellationToken);

        var entity = MapToEntity(dto);
        await db.Dashboards.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<DashboardReadDto?> UpdateAsync(DashboardUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Dashboards.FindAsync([dto.Id], cancellationToken);
        if (existing is null) return null;

        // Uniqueness check (exclude the current record by Id)
        await UniquenessHelper.EnsureUniqueAsync(
            db.Dashboards,
            d => d.Id != dto.Id
                 && d.Category == FormatTextHelper.NormalizeRequired(dto.Category)
                 && d.Label == FormatTextHelper.NormalizeRequired(dto.Label)
                 && d.Action == FormatTextHelper.NormalizeRequired(dto.Action)
                 && d.OwnerPermission == FormatTextHelper.NormalizeRequired(dto.OwnerPermission),
            "A same dashboard already exists.",
            cancellationToken);

        // Normalize only scalar properties; leave navigations intact
        existing.Category = FormatTextHelper.NormalizeRequired(dto.Category);
        existing.Label = FormatTextHelper.NormalizeRequired(dto.Label);
        existing.Action = FormatTextHelper.NormalizeRequired(dto.Action);
        existing.Enabled = dto.Enabled;
        existing.Icon = FormatTextHelper.NormalizeRequired(dto.Icon);           // Bootstrap icon classes are lowercase
        existing.Route = FormatTextHelper.NormalizeRequired(dto.Route);         // keep route lowercase for consistency
        existing.OwnerPermission = FormatTextHelper.NormalizeRequired(dto.OwnerPermission);
        existing.DisplayOrder = dto.DisplayOrder;

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Dashboards.FindAsync([id], cancellationToken);
        if (entity is null) return false;

        db.Dashboards.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static DashboardReadDto MapToDto(DashboardEntity entity) => new()
    {
        Id = entity.Id,
        Category = entity.Category,
        Label = entity.Label,
        Action = entity.Action,
        Enabled = entity.Enabled,
        Icon = FormatTextHelper.NormalizeRequired(entity.Icon),
        Route = FormatTextHelper.NormalizeRequired(entity.Route),
        OwnerPermission = FormatTextHelper.NormalizeRequired(entity.OwnerPermission),
        DisplayOrder = entity.DisplayOrder
    };

    private static DashboardEntity MapToEntity(DashboardBaseDto dto) => new()
    {
        Category = FormatTextHelper.NormalizeRequired(dto.Category),
        Label = FormatTextHelper.NormalizeRequired(dto.Label),
        Action = FormatTextHelper.NormalizeRequired(dto.Action),
        Enabled = dto.Enabled,
        Icon = FormatTextHelper.NormalizeRequired(dto.Icon),
        Route = FormatTextHelper.NormalizeRequired(dto.Route),
        OwnerPermission = FormatTextHelper.NormalizeRequired(dto.OwnerPermission),
        DisplayOrder = dto.DisplayOrder
    };
}
