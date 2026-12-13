using System.ComponentModel.DataAnnotations;
using Mams.Core.Constants;

namespace Mams.Core.Dtos;

public sealed record TicketDto
{
    public int Id { get; init; }
    public string TicketNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? ResolutionNotes { get; init; }
    public int MedicalAssetId { get; init; }
    public string AssetTag { get; init; } = string.Empty;
    public string AssetName { get; init; } = string.Empty;
    public int ReportedByUserId { get; init; }
    public string ReportedByName { get; init; } = string.Empty;
    public int? AssignedToUserId { get; init; }
    public string? AssignedToName { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? DueDate { get; init; }
    public DateTime? ResolvedAtUtc { get; init; }
    public DateTime? ClosedAtUtc { get; init; }
}

public sealed class TicketCreateDto
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = TicketConstants.Categories.CorrectiveRepair;

    [Required, StringLength(30)]
    public string Priority { get; set; } = TicketConstants.Priorities.Medium;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a medical asset.")]
    public int MedicalAssetId { get; set; }

    public int? AssignedToUserId { get; set; }

    public DateTime? DueDate { get; set; }

    [StringLength(1500)]
    public string? Description { get; set; }
}

public sealed class TicketUpdateDto
{
    public int Id { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = TicketConstants.Categories.CorrectiveRepair;

    [Required, StringLength(30)]
    public string Priority { get; set; } = TicketConstants.Priorities.Medium;

    public DateTime? DueDate { get; set; }

    [StringLength(1500)]
    public string? Description { get; set; }
}

public sealed record DashboardStatsDto
{
    public int TotalAssets { get; init; }
    public int ActiveAssets { get; init; }
    public int MaintenanceAssets { get; init; }
    public int OpenTickets { get; init; }
    public int CriticalOpenTickets { get; init; }
    public int ResolvedTickets { get; init; }
    public int DepartmentsCount { get; init; }
    public int LocationsCount { get; init; }
    public int PendingApprovalsCount { get; init; }
    public int ActiveUsersCount { get; init; }
}
