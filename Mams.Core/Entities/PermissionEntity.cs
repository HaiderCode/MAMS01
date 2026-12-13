using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(Name), IsUnique = true)]
public class PermissionEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public ICollection<RolePermissionEntity> RolePermissions { get; set; } = [];
}
