// MedicalAssetEntity.cs

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Entities;

/// <summary>
/// Medical asset master record capturing identification, classification, lifecycle, costs, and responsibility.
/// </summary>

[Index(nameof(Barcode), IsUnique = true)]
[Index(nameof(SerialNumber), IsUnique = true)]
public class MedicalAssetEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(255, MinimumLength = 6)]
    public string Barcode { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string PartNumber { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Brand { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Model { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Type { get; set; }

    [StringLength(255)]
    public string? Manufacturer { get; set; }

    [StringLength(255)]
    public string? ManufacturerCountry { get; set; }

    public DateTime? ManufacturerDate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required, StringLength(100)]
    public string Kind { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string RiskLevel { get; set; } = string.Empty;

    [Required]
    public DateTime PurchaseDate { get; set; }

    [Required]
    public DateTime InstallationDate { get; set; }

    [Required]
    public DateTime CommissionDate { get; set; }

    [Required]
    public int LifeSpan { get; set; } = 1;

    [Required, StringLength(100)]
    public string Status { get; set; } = string.Empty;

    [Required]
    public decimal PurchaseCost { get; set; }

    [StringLength(255)]
    public string? RegulatoryCertificateNumber { get; set; }

    [StringLength(2000)]
    public string? Note { get; set; }


    // Navigation: Asset belong to one location at a time
    public int? LocationEntityId { get; set; }

    [DeleteBehavior(DeleteBehavior.SetNull)]
    public LocationEntity? LocationEntity { get; set; }

    public ICollection<ServiceTicketEntity> ServiceTicketEntities { get; set; } = [];
}
