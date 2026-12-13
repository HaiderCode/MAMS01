using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Data;
using Mams.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Mams.Service.Services;

public sealed class AssetService(IDbContextFactory<MamsDbContext> contextFactory) : IAssetService
{
    public async Task<List<AssetDto>> GetAssetsAsync(
        string? search = null,
        string? status = null,
        string? category = null,
        int? departmentId = null,
        CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var query = db.MedicalAssets
            .AsNoTracking()
            .Include(a => a.Location)
                .ThenInclude(l => l!.Department)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(a => a.Category == category);

        if (departmentId is > 0)
            query = query.Where(a => a.Location != null && a.Location.DepartmentId == departmentId.Value);

        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(ct);

        var dtos = items.Select(a => new AssetDto
        {
            Id = a.Id,
            AssetTag = a.AssetTag,
            SerialNumber = a.SerialNumber,
            Name = a.Name,
            Category = a.Category,
            Manufacturer = a.Manufacturer,
            Model = a.Model,
            Supplier = a.Supplier,
            Status = a.Status,
            PurchaseDate = a.PurchaseDate,
            PurchaseCost = a.PurchaseCost,
            WarrantyExpiryDate = a.WarrantyExpiryDate,
            LocationId = a.LocationId,
            LocationDisplay = a.Location is null
                ? "Unassigned"
                : $"{a.Location.Department?.Name} ({a.Location.Department?.Code}) — {a.Location.Building}, Fl {a.Location.Floor}, Rm {a.Location.Room}",
            Notes = a.Notes,
            CreatedAtUtc = a.CreatedAtUtc
        });

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            dtos = dtos.Where(a =>
                a.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.SerialNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Manufacturer.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Model.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.LocationDisplay.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return [.. dtos];
    }

    public async Task<AssetFormDto?> GetAssetForEditAsync(int id, CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var a = await db.MedicalAssets.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return null;

        return new AssetFormDto
        {
            Id = a.Id,
            AssetTag = a.AssetTag,
            SerialNumber = a.SerialNumber,
            Name = a.Name,
            Category = a.Category,
            Manufacturer = a.Manufacturer,
            Model = a.Model,
            Supplier = a.Supplier,
            Status = a.Status,
            PurchaseDate = a.PurchaseDate,
            PurchaseCost = a.PurchaseCost,
            WarrantyExpiryDate = a.WarrantyExpiryDate,
            LocationId = a.LocationId,
            Notes = a.Notes
        };
    }

    public async Task<(bool Success, string? ErrorMessage, int? AssetId)> SaveAssetAsync(
        ClaimsPrincipal user,
        AssetFormDto dto,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(
            user,
            dto.Id == 0 ? PermissionsConstants.Assets.Create : PermissionsConstants.Assets.Edit);

        var serial = dto.SerialNumber.Trim().ToUpperInvariant();
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        if (await db.MedicalAssets.AnyAsync(a => a.Id != dto.Id && a.SerialNumber == serial, ct))
            return (false, $"Serial number '{serial}' is already registered.", null);

        if (dto.LocationId is > 0 && !await db.Locations.AnyAsync(l => l.Id == dto.LocationId.Value, ct))
            return (false, "Selected physical location does not exist.", null);

        var tag = string.IsNullOrWhiteSpace(dto.AssetTag)
            ? await GenerateNextAssetTagAsync(db, ct)
            : dto.AssetTag.Trim().ToUpperInvariant();

        if (await db.MedicalAssets.AnyAsync(a => a.Id != dto.Id && a.AssetTag == tag, ct))
            return (false, $"Asset tag '{tag}' is already in use.", null);

        MedicalAssetEntity entity;
        if (dto.Id == 0)
        {
            entity = new MedicalAssetEntity
            {
                AssetTag = tag,
                SerialNumber = serial,
                Name = dto.Name.Trim(),
                Category = dto.Category,
                Manufacturer = dto.Manufacturer.Trim(),
                Model = dto.Model.Trim(),
                Supplier = string.IsNullOrWhiteSpace(dto.Supplier) ? null : dto.Supplier.Trim(),
                Status = dto.Status,
                PurchaseDate = dto.PurchaseDate,
                PurchaseCost = dto.PurchaseCost,
                WarrantyExpiryDate = dto.WarrantyExpiryDate,
                LocationId = dto.LocationId is > 0 ? dto.LocationId : null,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };
            db.MedicalAssets.Add(entity);
        }
        else
        {
            var existing = await db.MedicalAssets.FirstOrDefaultAsync(a => a.Id == dto.Id, ct);
            if (existing is null) return (false, "Medical asset not found.", null);

            entity = existing;
            entity.AssetTag = tag;
            entity.SerialNumber = serial;
            entity.Name = dto.Name.Trim();
            entity.Category = dto.Category;
            entity.Manufacturer = dto.Manufacturer.Trim();
            entity.Model = dto.Model.Trim();
            entity.Supplier = string.IsNullOrWhiteSpace(dto.Supplier) ? null : dto.Supplier.Trim();
            entity.Status = dto.Status;
            entity.PurchaseDate = dto.PurchaseDate;
            entity.PurchaseCost = dto.PurchaseCost;
            entity.WarrantyExpiryDate = dto.WarrantyExpiryDate;
            entity.LocationId = dto.LocationId is > 0 ? dto.LocationId : null;
            entity.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
            entity.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return (true, null, entity.Id);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAssetAsync(
        ClaimsPrincipal user,
        int id,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Assets.Delete);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var entity = await db.MedicalAssets.Include(a => a.Tickets).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity is null) return (false, "Medical asset not found.");

        if (entity.Tickets.Count > 0)
            return (false, $"Cannot delete '{entity.AssetTag}' because it has {entity.Tickets.Count} linked service ticket(s).");

        db.MedicalAssets.Remove(entity);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    private static async Task<string> GenerateNextAssetTagAsync(MamsDbContext db, CancellationToken ct)
    {
        var nextNumber = (await db.MedicalAssets.MaxAsync(a => (int?)a.Id, ct) ?? 0) + 1;
        string candidate;
        do
        {
            candidate = $"MAMS-{nextNumber:D4}";
            nextNumber++;
        }
        while (await db.MedicalAssets.AnyAsync(a => a.AssetTag == candidate, ct));

        return candidate;
    }
}
