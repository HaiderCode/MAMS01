using Mams.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Mams.Data;

public class MamsDbContext(DbContextOptions<MamsDbContext> options) : DbContext(options)
{
    public DbSet<RoleEntity> Roles => Set<RoleEntity>();
    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
    public DbSet<RolePermissionEntity> RolePermissions => Set<RolePermissionEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<DepartmentEntity> Departments => Set<DepartmentEntity>();
    public DbSet<LocationEntity> Locations => Set<LocationEntity>();
    public DbSet<MedicalAssetEntity> MedicalAssets => Set<MedicalAssetEntity>();
    public DbSet<ServiceTicketEntity> ServiceTickets => Set<ServiceTicketEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RolePermissionEntity>(b =>
        {
            b.HasKey(rp => new { rp.RoleId, rp.PermissionId });

            b.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoleEntity>(b =>
        {
            b.Property(x => x.Name).UseCollation("NOCASE");
        });

        modelBuilder.Entity<PermissionEntity>(b =>
        {
            b.Property(x => x.Name).UseCollation("NOCASE");
        });

        modelBuilder.Entity<UserEntity>(b =>
        {
            b.Property(x => x.EmailNormalized).UseCollation("NOCASE");
        });

        modelBuilder.Entity<DepartmentEntity>(b =>
        {
            b.Property(x => x.Name).UseCollation("NOCASE");
            b.Property(x => x.Code).UseCollation("NOCASE");
        });

        modelBuilder.Entity<LocationEntity>(b =>
        {
            b.Property(x => x.Building).UseCollation("NOCASE");
            b.Property(x => x.Floor).UseCollation("NOCASE");
            b.Property(x => x.Room).UseCollation("NOCASE");
        });

        modelBuilder.Entity<MedicalAssetEntity>(b =>
        {
            b.Property(x => x.AssetTag).UseCollation("NOCASE");
            b.Property(x => x.SerialNumber).UseCollation("NOCASE");
        });

        modelBuilder.Entity<ServiceTicketEntity>(b =>
        {
            b.Property(x => x.TicketNumber).UseCollation("NOCASE");
        });
    }
}
