// ServiceTicketDto.cs

using Mams.Core.Entities;

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

// Base Record
public record ServiceTicketBaseDto : IValidatableObject
{
    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Type { get; set; } = string.Empty;

    [StringLength(500)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Required, StringLength(100)]
    public string Stage { get; set; } = string.Empty;

    [Display(Name = "Expiration Date")]
    public DateTime? ExpirationDate { get; set; }

    [Display(Name = "Assigned Date")]
    public DateTime? AssignedDate { get; set; }

    [Display(Name = "Due Date")]
    public DateTime? DueDate { get; set; }

    // Navigation properties
    [Required]
    [Display(Name = "Related Medical Asset")]
    public int MedicalAssetId { get; set; }
    public MedicalAssetEntity? MedicalAsset { get; set; }

    [Display(Name = "Assigned First User")]
    public int? AssignedUserOneId { get; set; }
    public UserEntity? AssignedUserOne { get; set; }

    [Display(Name = "Assigned Second User")]
    public int? AssignedUserTwoId { get; set; }
    public UserEntity? AssignedUserTwo { get; set; }

    // Custom validation to ensure AssignedUserOne and AssignedUserTwo are not the same
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AssignedUserOneId.HasValue && AssignedUserTwoId.HasValue && AssignedUserOneId.Value == AssignedUserTwoId.Value)
            yield return new ValidationResult("Assigned First User and Assigned Second User cannot be the same.", [nameof(AssignedUserOneId), nameof(AssignedUserTwoId)]);
    }
}


// Create DTO
public sealed record ServiceTicketCreateDto : ServiceTicketBaseDto
{
    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public int CreatedUserId { get; set; }

    [Display(Name = "Created By")]
    public UserEntity? CreatedUser { get; set; }

}

// Update DTO
public sealed record ServiceTicketUpdateDto : ServiceTicketBaseDto
{
    [Required]
    public int Id { get; set; }

    [Display(Name = "Last Updated At")]
    public DateTime? LastUpdatedAt { get; set; }

    [Display(Name = "Resolved At")]
    public DateTime? ResolvedAt { get; set; }

    [StringLength(500), Display(Name = "Resolution Notes")]
    [DataType(DataType.MultilineText)]
    public string? ResolutionNotes { get; set; }
}

// Read DTO including associated users and asset
public sealed record ServiceTicketReadDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Stage { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
    public int CreatedUserId { get; init; }
    public UserEntity? CreatedUser { get; init; }

    public DateTime? LastUpdatedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }
    public string? ResolutionNotes { get; init; }
   
    public DateTime? ExpirationDate { get; init; }
    public DateTime? AssignedDate { get; init; }
    public DateTime? DueDate { get; init; }

    // Navigation properties
    public int MedicalAssetId { get; init; }
    public MedicalAssetEntity? MedicalAsset { get; init; }
    public int? AssignedUserOneId { get; init; }
    public UserEntity? AssignedUserOne { get; init; }
    public int? AssignedUserTwoId { get; init; }
    public UserEntity? AssignedUserTwo { get; init; }
}