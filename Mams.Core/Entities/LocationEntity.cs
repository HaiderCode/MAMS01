using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(DepartmentId), nameof(Building), nameof(Floor), nameof(Room), IsUnique = true)]
public class LocationEntity
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int DepartmentId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public DepartmentEntity? Department { get; set; }

    [Required, StringLength(100)]
    public string Building { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Floor { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Room { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notes { get; set; }

    public ICollection<MedicalAssetEntity> Assets { get; set; } = [];
}
