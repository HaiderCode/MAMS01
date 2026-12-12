// DepartmentRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

/// <summary>
/// EF Core repository for Department persistence.
/// Normalizes scalar properties before persistence (trim; collapse whitespace-only to null for optional fields).
/// </summary>
public class DepartmentRepository(IDbContextFactory<MamsDbContext> contextFactory) : IDepartmentRepository
{
    public async Task<DepartmentReadDto> AddAsync(DepartmentCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Uniqueness check
        await UniquenessHelper.EnsureUniqueAsync(
            db.Departments,
            d => d.Name == FormatTextHelper.NormalizeRequired(dto.Name),
            $"A department with the name '{dto.Name}' already exists.",
            cancellationToken);

        var entity = MapToEntity(dto);
        await db.Departments.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Departments.FindAsync([id], cancellationToken);
        if (entity is null) return false;
        db.Departments.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<DepartmentReadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name).ToListAsync(cancellationToken);

        return [.. entities.Select(MapToDto)];
    }

    public async Task<DepartmentReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Departments
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<DepartmentReadDto?> UpdateAsync(DepartmentUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Departments.FindAsync([dto.Id], cancellationToken);
        if (existing is null) return null;

        // Uniqueness check (exclude the current record by Id)
        await UniquenessHelper.EnsureUniqueAsync(
            db.Departments,
            d => d.Id != dto.Id 
            && d.Name == FormatTextHelper.NormalizeRequired(dto.Name),
            $"A department with the name '{dto.Name}' already exists.",
            cancellationToken);

        existing.Name = FormatTextHelper.NormalizeRequired(dto.Name);
        existing.Description = FormatTextHelper.NormalizeOptional(dto.Description);
        existing.DepartmentRepresentativeEntityId = dto.DepartmentRepresentativeId;

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }

    private static DepartmentReadDto MapToDto(DepartmentEntity entity) => new()
    {
        Id = entity.Id,
        Name = FormatTextHelper.ToTitleCase(entity.Name),
        Description = FormatTextHelper.NormalizeOptional(entity.Description),
        DepartmentRepresentativeId = entity.DepartmentRepresentativeEntityId,
    };

    private static DepartmentEntity MapToEntity(DepartmentBaseDto dto)
    {
        var entity = new DepartmentEntity
        {
            Name = FormatTextHelper.NormalizeRequired(dto.Name),
            Description = FormatTextHelper.NormalizeOptional(dto.Description)
        };

        // Set properties specific to Create DTO to delay validation until persistence
        if (dto is DepartmentCreateDto createDto)
        {
            entity.DepartmentRepresentativeEntityId = createDto.DepartmentRepresentativeId
                ?? throw new InvalidOperationException("Representative is required before persistence");
        }

        return entity;
    }
}
