// DatabaseInitializerService.cs

using Mams.Core.Constants;
using Mams.Core.Entities;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Mams.Data.Services;

/// <summary>
/// Hosted service that initializes the SQLite database schema and seeds initial data
/// (roles, permissions, dashboard cards, and default local demo accounts).
/// Uses Entities only — no dependency on Service layer.
/// </summary>
public sealed class DatabaseInitializerService(
    IDbContextFactory<MamsDbContext> contextFactory,
    IConfiguration? configuration = null) : IHostedService
{
    // Precomputed Argon2id hash (16-byte salt, 8 parallelism, 4 iterations, 65536 KB memory) for "DefaultAdmin!123"
    private const string DefaultDemoPasswordHash = "iZAT21Uyg0x8ZUbSVhS2Ig==.RY9HlBP5l3iquwZQnbIeiOb6m7XPMdwRwnQOlWPbSbE=";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        try
        {
            if (db.Database.IsSqlite())
            {
                var connectionString = db.Database.GetConnectionString();
                if (!string.IsNullOrWhiteSpace(connectionString))
                {
                    var builder = new SqliteConnectionStringBuilder(connectionString);
                    if (!string.IsNullOrWhiteSpace(builder.DataSource) && builder.DataSource != ":memory:")
                    {
                        var fullPath = Path.GetFullPath(builder.DataSource);
                        var parentDir = Path.GetDirectoryName(fullPath);
                        if (!string.IsNullOrWhiteSpace(parentDir))
                        {
                            Directory.CreateDirectory(parentDir);
                        }
                    }
                }
            }

            await db.Database.EnsureCreatedAsync(cancellationToken);

            if (db.Database.IsSqlite())
            {
                await db.Database.ExecuteSqlRawAsync(
                    "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON;",
                    cancellationToken);
            }

            // Seed roles
            foreach (var roleName in RolesConstants.GetAll())
            {
                var normalizedRoleName = roleName.Trim().ToLowerInvariant();
                if (!await db.Roles.AnyAsync(r => r.RoleName == normalizedRoleName, cancellationToken))
                {
                    await db.Roles.AddAsync(new RoleEntity { RoleName = normalizedRoleName }, cancellationToken);
                }
            }

            // Seed permissions
            foreach (var permName in PermissionsConstants.GetAll())
            {
                var normalizedPermName = permName.Trim().ToLowerInvariant();
                if (!await db.Permissions.AnyAsync(p => p.PermissionName == normalizedPermName, cancellationToken))
                {
                    await db.Permissions.AddAsync(new PermissionEntity { PermissionName = normalizedPermName }, cancellationToken);
                }
            }

            await db.SaveChangesAsync(cancellationToken);

            // Seed role → permissions
            await EnsureRolePermissionsAsync(db, RolesConstants.Admin,
            [
                PermissionsConstants.User.View,
                PermissionsConstants.User.Edit,
                PermissionsConstants.User.Create,
                PermissionsConstants.User.Delete,

                PermissionsConstants.Asset.View,
                PermissionsConstants.Asset.Edit,
                PermissionsConstants.Asset.Create,
                PermissionsConstants.Asset.Delete,

                PermissionsConstants.Department.View,
                PermissionsConstants.Department.Edit,
                PermissionsConstants.Department.Create,
                PermissionsConstants.Department.Delete,

                PermissionsConstants.Location.View,
                PermissionsConstants.Location.Edit,
                PermissionsConstants.Location.Create,
                PermissionsConstants.Location.Delete,

                PermissionsConstants.DepartmentRepresentative.View,
                PermissionsConstants.DepartmentRepresentative.Edit,
                PermissionsConstants.DepartmentRepresentative.Create,
                PermissionsConstants.DepartmentRepresentative.Delete,

                PermissionsConstants.Report.View,
                PermissionsConstants.Report.Edit,
                PermissionsConstants.Report.Create,
                PermissionsConstants.Report.Delete,
                PermissionsConstants.Report.Export,

                PermissionsConstants.Dashboard.View,
                PermissionsConstants.Dashboard.Edit,
                PermissionsConstants.Dashboard.Create,
                PermissionsConstants.Dashboard.Delete,

                PermissionsConstants.Setting.EmailTemplate,
                PermissionsConstants.Setting.SystemEmail,
                PermissionsConstants.Setting.Notification,
                PermissionsConstants.Setting.AdminEmailAddress,
                PermissionsConstants.Setting.SystemSettings,
                PermissionsConstants.Setting.License,

                PermissionsConstants.Ticket.View,
                PermissionsConstants.Ticket.Edit,
                PermissionsConstants.Ticket.Create,
                PermissionsConstants.Ticket.Delete,
            ], cancellationToken);

            await EnsureRolePermissionsAsync(db, RolesConstants.Superuser,
            [
                PermissionsConstants.User.View,
                PermissionsConstants.User.Edit,

                PermissionsConstants.Asset.View,
                PermissionsConstants.Asset.Edit,
                PermissionsConstants.Asset.Create,

                PermissionsConstants.Department.View,
                PermissionsConstants.Department.Edit,

                PermissionsConstants.Location.View,
                PermissionsConstants.Location.Edit,

                PermissionsConstants.DepartmentRepresentative.View,
                PermissionsConstants.DepartmentRepresentative.Edit,

                PermissionsConstants.Report.View,
                PermissionsConstants.Report.Edit,
                PermissionsConstants.Report.Create,
                PermissionsConstants.Report.Export,

                PermissionsConstants.Dashboard.View,
                PermissionsConstants.Dashboard.Edit,

                PermissionsConstants.Ticket.View,
                PermissionsConstants.Ticket.Edit,
                PermissionsConstants.Ticket.Create,
            ], cancellationToken);

            await EnsureRolePermissionsAsync(db, RolesConstants.User,
            [
                PermissionsConstants.User.View,
                PermissionsConstants.User.Edit, // enforce "self-only" at application layer

                PermissionsConstants.Asset.View,

                PermissionsConstants.Department.View,

                PermissionsConstants.Location.View,

                PermissionsConstants.DepartmentRepresentative.View,

                PermissionsConstants.Report.View,
                PermissionsConstants.Report.Create,
                PermissionsConstants.Report.Export,

                PermissionsConstants.Dashboard.View,

                PermissionsConstants.Ticket.View,
                PermissionsConstants.Ticket.Edit,
                PermissionsConstants.Ticket.Create,
            ], cancellationToken);

            await db.SaveChangesAsync(cancellationToken);

            // Seed complete, idempotent set of enabled Dashboard cards for all real UI routes
            await EnsureDashboardCardsAsync(db, cancellationToken);

            // Seed default local demo accounts (admin@mams.local, suser@mams.local, user@mams.local)
            var configuredMaxUsers = configuration?.GetValue<int?>("MamsSettings:MaxActiveUsers")
                ?? MamsLimitsConstants.DefaultMaxActiveUsers;
            var maxActiveUsers = Math.Clamp(configuredMaxUsers, 1, MamsLimitsConstants.DefaultMaxActiveUsers);

            await EnsureSeedUserAsync(
                db,
                RolesConstants.Admin,
                "admin@mams.local",
                "Default",
                "System",
                "Admin",
                checkExistingByRole: true,
                maxActiveUsers,
                cancellationToken);

            await EnsureSeedUserAsync(
                db,
                RolesConstants.Superuser,
                "suser@mams.local",
                "Default",
                "System",
                "Superuser",
                checkExistingByRole: true,
                maxActiveUsers,
                cancellationToken);

            await EnsureSeedUserAsync(
                db,
                RolesConstants.User,
                "user@mams.local",
                "Default",
                "System",
                "UserOnly",
                checkExistingByRole: true,
                maxActiveUsers,
                cancellationToken);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Database initialization failed: {ex.Message}");
            throw;
        }
    }

    private static async Task EnsureDashboardCardsAsync(MamsDbContext db, CancellationToken cancellationToken)
    {
        DashboardEntity[] defaultCards =
        [
            // General category
            new()
            {
                Category = DashboardConstants.Categories.General,
                Label = DashboardConstants.Labels.Asset,
                Action = DashboardConstants.Actions.Read,
                Enabled = true,
                Icon = "bi bi-heart-pulse",
                Route = "/assets",
                OwnerPermission = PermissionsConstants.Asset.View,
                DisplayOrder = 1
            },
            new()
            {
                Category = DashboardConstants.Categories.General,
                Label = DashboardConstants.Labels.Department,
                Action = DashboardConstants.Actions.Read,
                Enabled = true,
                Icon = "bi bi-building",
                Route = "/departments",
                OwnerPermission = PermissionsConstants.Department.View,
                DisplayOrder = 2
            },
            new()
            {
                Category = DashboardConstants.Categories.General,
                Label = DashboardConstants.Labels.DepartmentRepresentative,
                Action = DashboardConstants.Actions.Read,
                Enabled = true,
                Icon = "bi bi-person-badge",
                Route = "/department/representatives",
                OwnerPermission = PermissionsConstants.DepartmentRepresentative.View,
                DisplayOrder = 3
            },
            new()
            {
                Category = DashboardConstants.Categories.General,
                Label = DashboardConstants.Labels.Location,
                Action = DashboardConstants.Actions.Read,
                Enabled = true,
                Icon = "bi bi-geo-alt",
                Route = "/locations",
                OwnerPermission = PermissionsConstants.Location.View,
                DisplayOrder = 4
            },
            new()
            {
                Category = DashboardConstants.Categories.General,
                Label = DashboardConstants.Labels.ServiceTicket,
                Action = DashboardConstants.Actions.Read,
                Enabled = true,
                Icon = "bi bi-ticket-detailed",
                Route = "/tickets",
                OwnerPermission = PermissionsConstants.Ticket.View,
                DisplayOrder = 5
            },

            // Management category
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Asset,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-plus-circle",
                Route = "/asset/manage/create",
                OwnerPermission = PermissionsConstants.Asset.Create,
                DisplayOrder = 1
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Department,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-building-add",
                Route = "/department/manage/create",
                OwnerPermission = PermissionsConstants.Department.Create,
                DisplayOrder = 2
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.DepartmentRepresentative,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-person-plus",
                Route = "/department/representative/manage/create",
                OwnerPermission = PermissionsConstants.DepartmentRepresentative.Create,
                DisplayOrder = 3
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Location,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-geo-alt-fill",
                Route = "/location/manage/create",
                OwnerPermission = PermissionsConstants.Location.Create,
                DisplayOrder = 4
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.ServiceTicket,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-ticket-perforated",
                Route = "/ticket/manage/create",
                OwnerPermission = PermissionsConstants.Ticket.Create,
                DisplayOrder = 5
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Dashboard,
                Action = DashboardConstants.Actions.Create,
                Enabled = true,
                Icon = "bi bi-speedometer2",
                Route = "/settings/dashboard/manage/create",
                OwnerPermission = PermissionsConstants.Dashboard.Create,
                DisplayOrder = 6
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Dashboard,
                Action = DashboardConstants.Actions.Edit,
                Enabled = true,
                Icon = "bi bi-pencil-square",
                Route = "/settings/dashboard/list/manage/edit",
                OwnerPermission = PermissionsConstants.Dashboard.Edit,
                DisplayOrder = 7
            },
            new()
            {
                Category = DashboardConstants.Categories.Management,
                Label = DashboardConstants.Labels.Dashboard,
                Action = DashboardConstants.Actions.Delete,
                Enabled = true,
                Icon = "bi bi-trash",
                Route = "/settings/dashboard/list/manage/delete",
                OwnerPermission = PermissionsConstants.Dashboard.Delete,
                DisplayOrder = 8
            },
        ];

        var addedAny = false;
        foreach (var card in defaultCards)
        {
            var exists = await db.Dashboards.AnyAsync(
                d => d.Category == card.Category &&
                     d.Label == card.Label &&
                     d.Action == card.Action &&
                     d.OwnerPermission == card.OwnerPermission,
                cancellationToken);

            if (!exists)
            {
                await db.Dashboards.AddAsync(card, cancellationToken);
                addedAny = true;
            }
        }

        if (addedAny)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureSeedUserAsync(
        MamsDbContext db,
        string roleName,
        string email,
        string firstName,
        string middleName,
        string lastName,
        bool checkExistingByRole,
        int maxActiveUsers,
        CancellationToken cancellationToken)
    {
        var normalizedRoleName = roleName.Trim().ToLowerInvariant();
        var roleId = await db.Roles
            .Where(r => r.RoleName == normalizedRoleName)
            .Select(r => r.Id)
            .FirstAsync(cancellationToken);

        var normalizedEmail = email.Trim().ToUpperInvariant();
        var exists = await db.Users.AnyAsync(
            u => u.EmailNormalized == normalizedEmail || (checkExistingByRole && u.RoleEntityId == roleId),
            cancellationToken);

        if (!exists)
        {
            var activeUserCount = await db.Users.CountAsync(u => u.ActiveState && u.UserConfirmed, cancellationToken);
            if (activeUserCount >= maxActiveUsers)
            {
                return;
            }

            var user = new UserEntity
            {
                FirstName = firstName,
                MiddleName = middleName,
                LastName = lastName,
                Email = email.Trim().ToLowerInvariant(),
                EmailNormalized = normalizedEmail,
                PasswordHash = DefaultDemoPasswordHash,
                ActiveState = true,
                UserConfirmed = true,
                CreatedAtUtc = DateTime.UtcNow,
                RoleEntityId = roleId
            };
            await db.Users.AddAsync(user, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureRolePermissionsAsync(
        MamsDbContext db,
        string roleName,
        IEnumerable<string> permissions,
        CancellationToken cancellationToken)
    {
        var normalizedRoleName = roleName.Trim().ToLowerInvariant();
        var role = await db.Roles.FirstAsync(r => r.RoleName == normalizedRoleName, cancellationToken);

        var existingPermIds = await db.RolePermissions
            .Where(rp => rp.RoleId == role.Id)
            .Select(rp => rp.PermissionId)
            .ToListAsync(cancellationToken);

        var perms = await db.Permissions
            .Where(p => permissions.Contains(p.PermissionName))
            .ToListAsync(cancellationToken);

        foreach (var perm in perms)
        {
            if (!existingPermIds.Contains(perm.Id))
            {
                await db.RolePermissions.AddAsync(new RolePermissionEntity
                {
                    RoleId = role.Id,
                    RoleEntity = role,
                    PermissionId = perm.Id,
                    PermissionEntity = perm
                }, cancellationToken);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
