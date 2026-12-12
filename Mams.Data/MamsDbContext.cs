// MamsDbContext.cs

using Mams.Core.Entities;

using Microsoft.EntityFrameworkCore;

namespace Mams.Data;

public class MamsDbContext(DbContextOptions<MamsDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users { get; set; } = null!;
    public DbSet<RoleEntity> Roles { get; set; } = null!;
    public DbSet<PermissionEntity> Permissions { get; set; } = null!;
    public DbSet<RolePermissionEntity> RolePermissions { get; set; } = null!;
    public DbSet<UserPermissionEntity> UserPermissions { get; set; } = null!;
    public DbSet<DashboardEntity> Dashboards { get; set; } = null!;
    public DbSet<MedicalAssetEntity> MedicalAssets { get; set; } = null!;
    public DbSet<DepartmentEntity> Departments { get; set; } = null!;
    public DbSet<DepartmentRepresentativeEntity> DepartmentRepresentatives { get; set; } = null!;
    public DbSet<LocationEntity> Locations { get; set; } = null!;
    public DbSet<ServiceTicketEntity> ServiceTickets { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // RolePermission (many-to-many join)
        modelBuilder.Entity<RolePermissionEntity>(b =>
        {
            b.HasKey(rp => new { rp.RoleId, rp.PermissionId });
            b.HasOne(rp => rp.RoleEntity)
                .WithMany(r => r.RolePermissionEntities)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(rp => rp.PermissionEntity)
                .WithMany(p => p.RolePermissionEntities)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // UserPermission (many-to-many join)
        modelBuilder.Entity<UserPermissionEntity>(b =>
        {
            b.HasKey(up => new { up.UserEntityId, up.PermissionEntityId });
            b.HasOne(up => up.UserEntity)
                .WithMany(u => u.UserPermissionEntities)
                .HasForeignKey(up => up.UserEntityId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(up => up.PermissionEntity)
                .WithMany(p => p.UserPermissionEntities)
                .HasForeignKey(up => up.PermissionEntityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Case-insensitive collation for unique-indexed string columns in SQLite
        modelBuilder.Entity<UserEntity>(b =>
            b.Property(u => u.EmailNormalized).UseCollation("NOCASE"));
        modelBuilder.Entity<RoleEntity>(b =>
            b.Property(r => r.RoleName).UseCollation("NOCASE"));
        modelBuilder.Entity<PermissionEntity>(b =>
            b.Property(p => p.PermissionName).UseCollation("NOCASE"));
        modelBuilder.Entity<DepartmentEntity>(b =>
            b.Property(d => d.Name).UseCollation("NOCASE"));
        modelBuilder.Entity<DepartmentRepresentativeEntity>(b =>
            b.Property(dr => dr.FullName).UseCollation("NOCASE"));
        modelBuilder.Entity<MedicalAssetEntity>(b =>
        {
            b.Property(m => m.Barcode).UseCollation("NOCASE");
            b.Property(m => m.SerialNumber).UseCollation("NOCASE");
        });
        modelBuilder.Entity<LocationEntity>(b =>
        {
            b.Property(l => l.Building).UseCollation("NOCASE");
            b.Property(l => l.Wing).UseCollation("NOCASE");
            b.Property(l => l.Block).UseCollation("NOCASE");
            b.Property(l => l.Floor).UseCollation("NOCASE");
            b.Property(l => l.Room).UseCollation("NOCASE");
        });
        modelBuilder.Entity<DashboardEntity>(b =>
        {
            b.Property(d => d.Category).UseCollation("NOCASE");
            b.Property(d => d.Label).UseCollation("NOCASE");
            b.Property(d => d.Action).UseCollation("NOCASE");
            b.Property(d => d.OwnerPermission).UseCollation("NOCASE");
        });
    }
}
