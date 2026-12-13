using System.ComponentModel.DataAnnotations;
using Mams.Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(AssetTag), IsUnique = true)]
[Index(nameof(SerialNumber), IsUnique = true)]
public class MedicalAssetEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string AssetTag { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = AssetConstants.Categories.Diagnostic;

    [Required, StringLength(120)]
    public string Manufacturer { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Model { get; set; } = string.Empty;

    [StringLength(120)]
    public string? Supplier { get; set; }

    [Required, StringLength(40)]
    public string Status { get; set; } = AssetConstants.Statuses.Active;

    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchaseCost { get; set; }
    public DateTime? WarrantyExpiryDate { get; set; }

    public int? LocationId { get; set; }

    [DeleteBehavior(DeleteBehavior.SetNull)]
    public LocationEntity? Location { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ServiceTicketEntity> Tickets { get; set; } = [];
}
