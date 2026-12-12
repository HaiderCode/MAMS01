// ServiceTicketRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

public class ServiceTicketRepository(IDbContextFactory<MamsDbContext> contextFactory) : IServiceTicketRepository
{
    public async Task<ServiceTicketReadDto?> AddAsync(ServiceTicketCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = new ServiceTicketEntity
        {
            Title = FormatTextHelper.NormalizeRequired(dto.Title),
            Type = FormatTextHelper.NormalizeRequired(dto.Type),
            Description = FormatTextHelper.NormalizeOptional(dto.Description),
            Stage = FormatTextHelper.NormalizeRequired(dto.Stage),

            CreatedAt = dto.CreatedAt,
            CreatedUserId = dto.CreatedUserId,

            AssignedDate = dto.AssignedDate,
            ExpirationDate = dto.ExpirationDate,
            DueDate = dto.DueDate,

            MedicalAssetId = dto.MedicalAssetId,

            AssignedUserOneId = dto.AssignedUserOneId,
            AssignedUserTwoId = dto.AssignedUserTwoId
        };

        await db.ServiceTickets.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.ServiceTickets.FindAsync([id], cancellationToken);

        if (entity is null)
            return false;

        db.ServiceTickets.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<ServiceTicketReadDto>?> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.ServiceTickets
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(MapToDto)];
    }

    public async Task<ServiceTicketReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.ServiceTickets
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<ServiceTicketReadDto?> UpdateAsync(ServiceTicketUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.ServiceTickets.FindAsync([dto.Id], cancellationToken);
        if (existing is null)
            return null;

        // Update properties
        existing.Title = FormatTextHelper.NormalizeRequired(dto.Title);
        existing.Type = FormatTextHelper.NormalizeRequired(dto.Type);
        existing.Description = FormatTextHelper.NormalizeOptional(dto.Description);
        existing.Stage = FormatTextHelper.NormalizeRequired(dto.Stage);

        existing.LastUpdatedAt = dto.LastUpdatedAt;
        existing.DueDate = dto.DueDate;
        existing.ExpirationDate = dto.ExpirationDate;
        existing.ResolvedAt = dto.ResolvedAt;
        existing.ResolutionNotes = FormatTextHelper.NormalizeOptional(dto.ResolutionNotes);

        existing.MedicalAssetId = dto.MedicalAssetId;
        existing.AssignedDate = dto.AssignedDate;
        existing.AssignedUserOneId = dto.AssignedUserOneId;
        existing.AssignedUserTwoId = dto.AssignedUserTwoId;

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }

    private static ServiceTicketReadDto MapToDto(ServiceTicketEntity entity) => new()
    {
        Id = entity.Id,
        Title = entity.Title,
        Type = entity.Type,
        Description = entity.Description,
        Stage = entity.Stage,

        CreatedAt = entity.CreatedAt,
        CreatedUserId = entity.CreatedUserId,
        CreatedUser = entity.CreatedUser,

        LastUpdatedAt = entity.LastUpdatedAt,
        ResolvedAt = entity.ResolvedAt,
        ResolutionNotes = entity.ResolutionNotes,

        ExpirationDate = entity.ExpirationDate,
        AssignedDate = entity.AssignedDate,
        DueDate = entity.DueDate,

        MedicalAssetId = entity.MedicalAssetId,
        MedicalAsset = entity.MedicalAsset,

        AssignedUserOneId = entity.AssignedUserOneId,
        AssignedUserOne = entity.AssignedUserOne,

        AssignedUserTwoId = entity.AssignedUserTwoId,
        AssignedUserTwo = entity.AssignedUserTwo
    };
}
