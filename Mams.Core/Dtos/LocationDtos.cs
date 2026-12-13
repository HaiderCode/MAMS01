using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Dtos;

public sealed record DepartmentDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? RepresentativeName { get; init; }
    public string? RepresentativePhone { get; init; }
    public string? Description { get; init; }
    public int LocationCount { get; init; }
}

public sealed class DepartmentFormDto
{
    public int Id { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [StringLength(120)]
    public string? RepresentativeName { get; set; }

    [StringLength(40)]
    public string? RepresentativePhone { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}

public sealed record LocationDto
{
    public int Id { get; init; }
    public int DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;
    public string DepartmentCode { get; init; } = string.Empty;
    public string Building { get; init; } = string.Empty;
    public string Floor { get; init; } = string.Empty;
    public string Room { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public int AssetCount { get; init; }

    public string DisplayLabel => $"{DepartmentName} ({DepartmentCode}) — {Building}, Floor {Floor}, Room {Room}";
}

public sealed class LocationFormDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    public int DepartmentId { get; set; }

    [Required, StringLength(100)]
    public string Building { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Floor { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Room { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notes { get; set; }
}
