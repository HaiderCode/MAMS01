// LocationDto.cs

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

// Base record
public record LocationBaseDto
{
    [Required, StringLength(255)]
    [RegularExpression(@"^\S.*$", ErrorMessage = "Building cannot start with whitespace.")]
    public string Building { get; set; } = string.Empty;

    [StringLength(25)]
    public string? Wing { get; set; }

    [StringLength(25)]
    public string? Block { get; set; }

    [Required, StringLength(50)]
    [RegularExpression(@"^\S.*$", ErrorMessage = "Floor cannot start with whitespace.")]
    public string Floor { get; set; } = string.Empty;

    [Required, StringLength(255)]
    [RegularExpression(@"^\S.*$", ErrorMessage = "Room cannot start with whitespace.")]
    public string Room { get; set; } = string.Empty;

    // Relation: a location has one department
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }
}

// Create DTO
public sealed record LocationCreateDto : LocationBaseDto
{   
}

// Update DTO
public sealed record LocationUpdateDto : LocationBaseDto
{
    [Required]
    public int Id { get; set; }
}

// Read DTO including associated department
public sealed record LocationReadDto
{
    public int Id { get; init; }
    public string Building { get; init; } = string.Empty;
    public string? Wing { get; set; }
    public string? Block { get; init; }
    public string Floor { get; init; } = string.Empty;
    public string Room { get; init; } = string.Empty;

    // Relation: a location can have one department
    public int? DepartmentId { get; init; }

    // Relation: a location can have multiple medical assets
    public IReadOnlyCollection<MedicalAssetReadDto> MedicalAssets { get; init; } = [];
}