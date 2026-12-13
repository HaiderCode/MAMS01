using System.ComponentModel.DataAnnotations;
using Mams.Core.Constants;

namespace Mams.Core.Dtos;

public sealed record AssetDto
{
    public int Id { get; init; }
    public string AssetTag { get; init; } = string.Empty;
    public string SerialNumber { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string? Supplier { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime? PurchaseDate { get; init; }
    public decimal? PurchaseCost { get; init; }
    public DateTime? WarrantyExpiryDate { get; init; }
    public int? LocationId { get; init; }
    public string LocationDisplay { get; init; } = "Unassigned";
    public string? Notes { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class AssetFormDto
{
    public int Id { get; set; }

    [StringLength(50)]
    public string? AssetTag { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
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

    [Range(0, 100_000_000, ErrorMessage = "Purchase cost cannot be negative.")]
    public decimal? PurchaseCost { get; set; }

    public DateTime? WarrantyExpiryDate { get; set; }

    public int? LocationId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}
