using System.ComponentModel.DataAnnotations;
using Mams.Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(TicketNumber), IsUnique = true)]
public class ServiceTicketEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string TicketNumber { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = TicketConstants.Categories.CorrectiveRepair;

    [Required, StringLength(30)]
    public string Priority { get; set; } = TicketConstants.Priorities.Medium;

    [Required, StringLength(30)]
    public string Status { get; set; } = TicketConstants.Statuses.New;

    [StringLength(1500)]
    public string? Description { get; set; }

    [StringLength(1500)]
    public string? ResolutionNotes { get; set; }

    [Required]
    public int MedicalAssetId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public MedicalAssetEntity? MedicalAsset { get; set; }

    [Required]
    public int ReportedByUserId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public UserEntity? ReportedByUser { get; set; }

    public int? AssignedToUserId { get; set; }

    [DeleteBehavior(DeleteBehavior.SetNull)]
    public UserEntity? AssignedToUser { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
}
