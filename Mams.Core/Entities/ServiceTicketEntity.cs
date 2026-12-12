// ServiceTicketEntity.cs

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Entities;

public class ServiceTicketEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Type { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, StringLength(100)]
    public string Stage { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? LastUpdatedAt { get; set; }

    public DateTime? AssignedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? ExpirationDate { get; set; }
   
    public DateTime? ResolvedAt { get; set; }

    [StringLength(500)]
    public string? ResolutionNotes { get; set; }


    // Navigation properties

    [Required]
    public int CreatedUserId { get; set; }
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public UserEntity? CreatedUser { get; set; }

    public int? AssignedUserOneId { get; set; }
    [DeleteBehavior(DeleteBehavior.SetNull)]
    public UserEntity? AssignedUserOne { get; set; }

    public int? AssignedUserTwoId { get; set; }
    [DeleteBehavior(DeleteBehavior.SetNull)]
    public UserEntity? AssignedUserTwo { get; set; }


    [Required]
    public int MedicalAssetId { get; set; }
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public MedicalAssetEntity? MedicalAsset { get; set; }
}
