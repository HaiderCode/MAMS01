// UserEntity.cs

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;

namespace Mams.Core.Entities;

/// <summary>
/// Represents a system user (employee, admin).
/// Includes identity, authentication, and contact details.
/// </summary>
[Index(nameof(EmailNormalized), IsUnique = true)]
public class UserEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string MiddleName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(512)]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime? PasswordLastChangedUtc { get; set; }

    [Required, StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string EmailNormalized { get; set; } = string.Empty;

    public bool ActiveState { get; set; }

    public bool UserConfirmed { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    [StringLength(25)]
    public string? Gender { get; set; }

    public DateTime? BirthDate { get; set; }

    [StringLength(25)]
    public string? Title { get; set; }

    [StringLength(50)]
    public string? PhoneNumber { get; set; }

    [StringLength(50)]
    public string? Position { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    [StringLength(50)]
    public string? City { get; set; }

    [StringLength(50)]
    public string? Region { get; set; }

    [StringLength(50)]
    public string? PostalCode { get; set; }

    [StringLength(50)]
    public string? Country { get; set; }

    // Navigation: User Role
    [Required]
    public int RoleEntityId { get; set; }
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public RoleEntity RoleEntity { get; set; } = null!;

    // Navigation: Direct user permissions
    public ICollection<UserPermissionEntity> UserPermissionEntities { get; set; } = [];
}
