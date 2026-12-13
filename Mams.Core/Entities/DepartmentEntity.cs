using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(Name), IsUnique = true)]
[Index(nameof(Code), IsUnique = true)]
public class DepartmentEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [StringLength(120)]
    public string? RepresentativeName { get; set; }

    [StringLength(40)]
    public string? RepresentativePhone { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<LocationEntity> Locations { get; set; } = [];
}
