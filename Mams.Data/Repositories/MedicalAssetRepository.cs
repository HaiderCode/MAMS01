// MedicalAssetRepository.cs

using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Core.Helpers;
using Mams.Data.IRepositories;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data.Repositories;

/// <summary>
/// EF Core repository for Medical Asset persistence.
/// Normalizes scalar properties before persistence (trim; collapse whitespace-only to null for optional fields).
/// </summary>

public class MedicalAssetRepository(IDbContextFactory<MamsDbContext> contextFactory) : IMedicalAssetRepository
{
    public async Task<MedicalAssetReadDto> AddAsync(MedicalAssetCreateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Uniqueness check
        await UniquenessHelper.EnsureUniqueAsync(
            db.MedicalAssets,
               m => m.Barcode == FormatTextHelper.NormalizeRequired(dto.Barcode)
            || m.SerialNumber == FormatTextHelper.NormalizeRequired(dto.SerialNumber),
            "A medical asset with the same Barcode/serial number already exists.",
            cancellationToken);

        var entity = MapToEntity(dto);
        await db.MedicalAssets.AddAsync(entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.MedicalAssets.FindAsync([id], cancellationToken);
        if (entity is null) return false;
        db.MedicalAssets.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<MedicalAssetReadDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.MedicalAssets
            .AsNoTracking()
            .OrderBy(m => m.Barcode)
            .ThenBy(m => m.PartNumber)
            .ThenBy(m => m.Brand)
            .ThenBy(m => m.Name)
            .ToListAsync(cancellationToken);
        return [.. entities.Select(MapToDto)];
    }

    public async Task<MedicalAssetReadDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.MedicalAssets
            .AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        return entity is null ? null : MapToDto(entity);
    }

    public async Task<MedicalAssetReadDto?> UpdateAsync(MedicalAssetUpdateDto dto, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.MedicalAssets.FindAsync([dto.Id], cancellationToken);
        if (existing is null) return null;

        // Uniqueness check (exclude the current record by Id)
        await UniquenessHelper.EnsureUniqueAsync(
            db.MedicalAssets,
               m => m.Id != dto.Id
            && (m.Barcode == FormatTextHelper.NormalizeRequired(dto.Barcode)
            || m.SerialNumber == FormatTextHelper.NormalizeRequired(dto.SerialNumber)),
            "Another medical asset with the same Barcode/serial number already exists.",
            cancellationToken);

        // Apply updates
        existing.Barcode = FormatTextHelper.NormalizeRequired(dto.Barcode);
        existing.Name = FormatTextHelper.NormalizeRequired(dto.Name);
        existing.SerialNumber = FormatTextHelper.NormalizeRequired(dto.SerialNumber);
        existing.PartNumber = FormatTextHelper.NormalizeRequired(dto.PartNumber);
        existing.Brand = FormatTextHelper.NormalizeRequired(dto.Brand);
        existing.Model = FormatTextHelper.NormalizeRequired(dto.Model);
        existing.Type = FormatTextHelper.NormalizeOptional(dto.Type);
        existing.Manufacturer = FormatTextHelper.NormalizeOptional(dto.Manufacturer);
        existing.ManufacturerCountry = FormatTextHelper.NormalizeOptional(dto.ManufacturerCountry);
        existing.ManufacturerDate = dto.ManufacturerDate;
        existing.Description = FormatTextHelper.NormalizeOptional(dto.Description);
        existing.Kind = FormatTextHelper.NormalizeRequired(dto.Kind);
        existing.Category = FormatTextHelper.NormalizeRequired(dto.Category);
        existing.RiskLevel = FormatTextHelper.NormalizeRequired(dto.RiskLevel);
        existing.PurchaseDate = dto.PurchaseDate;
        existing.InstallationDate = dto.InstallationDate;
        existing.CommissionDate = dto.CommissionDate;
        existing.LifeSpan = dto.LifeSpan;
        existing.Status = FormatTextHelper.NormalizeRequired(dto.Status);
        existing.PurchaseCost = dto.PurchaseCost;
        existing.RegulatoryCertificateNumber = FormatTextHelper.NormalizeOptional(dto.RegulatoryCertificateNumber);
        existing.Note = FormatTextHelper.NormalizeOptional(dto.Notes);
        existing.LocationEntityId = dto.LocationReadDtoId;

        await db.SaveChangesAsync(cancellationToken);
        return MapToDto(existing);
    }


    private static MedicalAssetReadDto MapToDto(MedicalAssetEntity entity) => new()
    {
        Id = entity.Id,
        Barcode = FormatTextHelper.AllCapsRequired(entity.Barcode),
        Name = entity.Name,
        SerialNumber = FormatTextHelper.AllCapsRequired(entity.SerialNumber),
        PartNumber = FormatTextHelper.AllCapsRequired(entity.PartNumber),
        Brand = entity.Brand,
        Model = entity.Model,
        Type = entity.Type,
        Manufacturer = entity.Manufacturer,
        ManufacturerCountry = entity.ManufacturerCountry,
        ManufacturerDate = entity.ManufacturerDate,
        Description = entity.Description,
        Kind = entity.Kind,
        Category = entity.Category,
        RiskLevel = entity.RiskLevel,
        PurchaseDate = entity.PurchaseDate,
        InstallationDate = entity.InstallationDate,
        CommissionDate = entity.CommissionDate,
        LifeSpan = entity.LifeSpan,
        Status = entity.Status,
        PurchaseCost = entity.PurchaseCost,
        RegulatoryCertificateNumber = FormatTextHelper.AllCapsOptional(entity.RegulatoryCertificateNumber),
        Notes = entity.Note,
        LocationReadDtoId = entity.LocationEntityId,
    };

    private static MedicalAssetEntity MapToEntity(MedicalAssetBaseDto dto)
    {
        var entity = new MedicalAssetEntity
        {
            Barcode = FormatTextHelper.NormalizeRequired(dto.Barcode),
            Name = FormatTextHelper.NormalizeRequired(dto.Name),
            SerialNumber = FormatTextHelper.NormalizeRequired(dto.SerialNumber),
            PartNumber = FormatTextHelper.NormalizeRequired(dto.PartNumber),
            Brand = FormatTextHelper.NormalizeRequired(dto.Brand),
            Model = FormatTextHelper.NormalizeRequired(dto.Model),
            Type = FormatTextHelper.NormalizeOptional(dto.Type),
            Manufacturer = FormatTextHelper.NormalizeOptional(dto.Manufacturer),
            ManufacturerCountry = FormatTextHelper.NormalizeOptional(dto.ManufacturerCountry),
            ManufacturerDate = dto.ManufacturerDate ?? null,
            Description = FormatTextHelper.NormalizeOptional(dto.Description),
            Kind = FormatTextHelper.NormalizeRequired(dto.Kind),
            Category = FormatTextHelper.NormalizeRequired(dto.Category),
            RiskLevel = FormatTextHelper.NormalizeRequired(dto.RiskLevel),
            PurchaseDate = dto.PurchaseDate,
            InstallationDate = dto.InstallationDate,
            CommissionDate = dto.CommissionDate,
            LifeSpan = dto.LifeSpan,
            Status = FormatTextHelper.NormalizeRequired(dto.Status),
            PurchaseCost = dto.PurchaseCost,
            RegulatoryCertificateNumber = FormatTextHelper.NormalizeOptional(dto.RegulatoryCertificateNumber),
            Note = FormatTextHelper.NormalizeOptional(dto.Notes),
            LocationEntityId = dto.LocationReadDtoId ?? null,
        };
        return entity;
    }
}
