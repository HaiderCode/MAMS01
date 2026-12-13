using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Mams.Core.Entities;

[Index(nameof(EmailNormalized), IsUnique = true)]
public class UserEntity
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string EmailNormalized { get; set; } = string.Empty;

    [Required, MaxLength(512)]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(100)]
    public string? JobTitle { get; set; }

    [StringLength(40)]
    public string? PhoneNumber { get; set; }

    [Required]
    public int RoleId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public RoleEntity Role { get; set; } = null!;

    public bool IsActive { get; set; }
    public bool IsApproved { get; set; }

    [Required, StringLength(20)]
    public string ApprovalStatus { get; set; } = "Pending";

    [StringLength(300)]
    public string? RejectionReason { get; set; }

    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    public int? ApprovedByUserId { get; set; }
}
