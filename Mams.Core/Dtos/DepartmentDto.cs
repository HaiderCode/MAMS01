// DepartmentDto.cs

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

// Base record
public record DepartmentBaseDto
{
    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
}

// Create DTO
public sealed record DepartmentCreateDto : DepartmentBaseDto
{
    // Navigation: a department has one representative is optional to avoid validation errors on creation
    [Display(Name = "Department Representative")]
    public int? DepartmentRepresentativeId { get; set; }
}

// Update DTO
public sealed record DepartmentUpdateDto : DepartmentBaseDto
{
    [Required]
    public int Id { get; set; }

    // Navigation: a department has one representative is required
    [Required(ErrorMessage ="Representative Name is required!")]
    [Display(Name = "Department Representative")]
    public int DepartmentRepresentativeId { get; set; }
}

// Read DTO including associated locations
public sealed record DepartmentReadDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    // Navigation: a department has one representative
    [Display(Name = "Department Representative")]
    public int DepartmentRepresentativeId { get; init; }
}