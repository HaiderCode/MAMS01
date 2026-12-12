// DepartmentRepresentativeRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

/// <summary>
/// EF Core repository for Department Representative persistence.
/// Normalizes scalar properties before persistence (trim; collapse whitespace-only to null for optional fields).
///Uses IDbContextFactory to avoid DbContext concurrency issues.
/// </summary>
public class DepartmentRepresentativeRepository(IDbContextFactory<MamsDbContext> contextFactory) : IDepartmentRepresentativeRepository
{
    public async Task<List<DepartmentRepresentativeReadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.DepartmentRepresentatives
            .AsNoTracking()
            .OrderBy(dr => dr.FullName)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(MapToDto)];
    }

    public async Task<DepartmentRepresentativeReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.DepartmentRepresentatives
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<DepartmentRepresentativeReadDto?> UpdateAsync(DepartmentRepresentativeUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.DepartmentRepresentatives.FindAsync([dto.Id], cancellationToken);
        if (existing is null) return null;
        // Uniqueness check.
        await UniquenessHelper.EnsureUniqueAsync(
            db.DepartmentRepresentatives,
            dr => dr.Id != dto.Id
                && dr.FullName == FormatTextHelper.NormalizeRequired(dto.FullName),
            $"A department representative with the full name '{dto.FullName}' already exists.",
            cancellationToken);

        // Normalize only scalar properties; leave navigations intact
        existing.FullName = FormatTextHelper.NormalizeRequired(dto.FullName);
        existing.Position = FormatTextHelper.NormalizeOptional(dto.Position);
        existing.DepartmentRole = FormatTextHelper.NormalizeOptional(dto.DepartmentRole);

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }

    public async Task<DepartmentRepresentativeReadDto> AddAsync(DepartmentRepresentativeCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Uniqueness check.
        await UniquenessHelper.EnsureUniqueAsync(
            db.DepartmentRepresentatives,
            dr => dr.FullName == FormatTextHelper.NormalizeRequired(dto.FullName),
            $"A department representative with the full name '{dto.FullName}' already exists.",
            cancellationToken);

        var entity = MapToEntity(dto);
        await db.DepartmentRepresentatives.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.DepartmentRepresentatives.FindAsync([id], cancellationToken);
        if (entity is null) return false;

        db.DepartmentRepresentatives.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static DepartmentRepresentativeReadDto MapToDto(DepartmentRepresentativeEntity entity) => new()
    {
        Id = entity.Id,
        FullName = entity.FullName,
        Position = entity.Position,
        DepartmentRole = entity.DepartmentRole
    };
    private static DepartmentRepresentativeEntity MapToEntity(DepartmentRepresentativeBaseDto dto) => new()
    {
        FullName = FormatTextHelper.NormalizeRequired(dto.FullName),
        Position = FormatTextHelper.NormalizeOptional(dto.Position),
        DepartmentRole = FormatTextHelper.NormalizeOptional(dto.DepartmentRole)
    };
}
