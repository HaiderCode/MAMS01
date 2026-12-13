using Mams.Core.Constants;
using Mams.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Mams.Data.Services;

/// <summary>
/// Initializes the embedded SQLite WAL database and idempotently seeds roles, permissions,
/// and baseline local accounts within the 5-user license limit.
/// </summary>
public sealed class DatabaseInitializerService(
    IDbContextFactory<MamsDbContext> contextFactory,
    IConfiguration configuration) : IHostedService
{
    // Precomputed Argon2id hash for "DefaultAdmin!123" (16-byte salt, DoP=8, Iter=4, Mem=65536)
    private const string DefaultDemoPasswordHash =
        "iZAT21Uyg0x8ZUbSVhS2Ig==.RY9HlBP5l3iquwZQnbIeiOb6m7XPMdwRwnQOlWPbSbE=";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var dataSource = db.Database.GetDbConnection().DataSource;
        if (!string.IsNullOrWhiteSpace(dataSource))
        {
            var dir = Path.GetDirectoryName(dataSource);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON;",
            cancellationToken);

        await SeedRolesAndPermissionsAsync(db, cancellationToken);
        await SeedDefaultUsersAsync(db, cancellationToken);
    }

    private static async Task SeedRolesAndPermissionsAsync(MamsDbContext db, CancellationToken ct)
    {
        var roleDescriptions = new Dictionary<string, string>
        {
            [RolesConstants.Admin] = "Full system administration, user approvals, and all operations.",
            [RolesConstants.Superuser] = "Elevated operational access across locations, assets, and tickets.",
            [RolesConstants.Technician] = "Biomedical technician handling assigned service tickets and repairs.",
            [RolesConstants.User] = "Standard staff user who can view assets and report tickets."
        };

        foreach (var roleName in RolesConstants.GetAll())
        {
            if (!await db.Roles.AnyAsync(r => r.Name == roleName, ct))
            {
                db.Roles.Add(new RoleEntity
                {
                    Name = roleName,
                    Description = roleDescriptions.GetValueOrDefault(roleName)
                });
            }
        }

        foreach (var permName in PermissionsConstants.GetAll())
        {
            if (!await db.Permissions.AnyAsync(p => p.Name == permName, ct))
            {
                db.Permissions.Add(new PermissionEntity
                {
                    Name = permName,
                    Description = $"Permission for {permName}"
                });
            }
        }

        await db.SaveChangesAsync(ct);

        var rolesByName = await db.Roles.ToDictionaryAsync(r => r.Name, StringComparer.OrdinalIgnoreCase, ct);
        var permsByName = await db.Permissions.ToDictionaryAsync(p => p.Name, StringComparer.OrdinalIgnoreCase, ct);

        foreach (var (roleName, permNames) in PermissionsConstants.RolePermissionsMap)
        {
            if (!rolesByName.TryGetValue(roleName, out var role)) continue;

            var existingIds = await db.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.PermissionId)
                .ToListAsync(ct);

            foreach (var permName in permNames)
            {
                if (permsByName.TryGetValue(permName, out var perm) && !existingIds.Contains(perm.Id))
                {
                    db.RolePermissions.Add(new RolePermissionEntity
                    {
                        RoleId = role.Id,
                        PermissionId = perm.Id
                    });
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedDefaultUsersAsync(MamsDbContext db, CancellationToken ct)
    {
        var maxActive = Math.Clamp(
            configuration.GetValue<int?>("MamsSettings:MaxActiveUsers") ?? MamsLimitsConstants.DefaultMaxActiveUsers,
            1,
            MamsLimitsConstants.DefaultMaxActiveUsers);

        var currentActiveCount = await db.Users.CountAsync(u => u.IsActive && u.IsApproved, ct);
        var rolesByName = await db.Roles.ToDictionaryAsync(r => r.Name, StringComparer.OrdinalIgnoreCase, ct);

        var seedUsers = new[]
        {
            (Email: "admin@mams.local", FullName: "System Administrator", JobTitle: "BME Manager", Role: RolesConstants.Admin),
            (Email: "tech@mams.local", FullName: "Default Technician", JobTitle: "Biomedical Technician", Role: RolesConstants.Technician),
            (Email: "user@mams.local", FullName: "Default Staff User", JobTitle: "Clinical Staff", Role: RolesConstants.User)
        };

        foreach (var seed in seedUsers)
        {
            var normalized = seed.Email.ToUpperInvariant();
            if (await db.Users.AnyAsync(u => u.EmailNormalized == normalized, ct))
                continue;

            if (currentActiveCount >= maxActive)
                break;

            if (!rolesByName.TryGetValue(seed.Role, out var role))
                continue;

            db.Users.Add(new UserEntity
            {
                FullName = seed.FullName,
                Email = seed.Email,
                EmailNormalized = normalized,
                PasswordHash = DefaultDemoPasswordHash,
                JobTitle = seed.JobTitle,
                RoleId = role.Id,
                IsActive = true,
                IsApproved = true,
                ApprovalStatus = "Approved",
                CreatedAtUtc = DateTime.UtcNow,
                ApprovedAtUtc = DateTime.UtcNow
            });

            currentActiveCount++;
        }

        await db.SaveChangesAsync(ct);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
