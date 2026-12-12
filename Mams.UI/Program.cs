// Program.cs (Mams.UI)

using System.Security.Claims;

using Mams.Core.Constants;
using Mams.Data;
using Mams.Data.IRepositories;
using Mams.Data.Repositories;
using Mams.Data.Services;
using Mams.Service.Interfaces;
using Mams.Service.Services;
using Mams.UI.Components;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Mams.UI;

/// <summary>
/// Application entry point and host configuration.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        BuildMamsApp(args).Run();
    }

    /// <summary>
    /// Builds and configures the MAMS web application for either standalone web hosting or the desktop shell.
    /// </summary>
    public static WebApplication BuildMamsApp(string[] args, string? baseDirectoryOverride = null)
    {
        var builder = string.IsNullOrWhiteSpace(baseDirectoryOverride)
            ? WebApplication.CreateBuilder(args)
            : WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ContentRootPath = Path.GetFullPath(baseDirectoryOverride)
            });

        var baseDir = string.IsNullOrWhiteSpace(baseDirectoryOverride)
            ? builder.Environment.ContentRootPath
            : Path.GetFullPath(baseDirectoryOverride);

        // Blazor + Razor Components
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        // Controllers (API endpoints for Auth, etc. with antiforgery filter support)
        builder.Services.AddControllersWithViews();

        var rawConnectionString = builder.Configuration.GetConnectionString("MamsDbConnection");
        if (string.IsNullOrWhiteSpace(rawConnectionString) ||
            rawConnectionString.Equals("Your Connection String", StringComparison.OrdinalIgnoreCase))
        {
            rawConnectionString = "Data Source=Data/mams.db;Foreign Keys=True;Default Timeout=5;Pooling=True";
        }

        var sqliteBuilder = new SqliteConnectionStringBuilder(rawConnectionString);
        if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource) &&
            !sqliteBuilder.DataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase) &&
            !Path.IsPathRooted(sqliteBuilder.DataSource))
        {
            sqliteBuilder.DataSource = Path.GetFullPath(Path.Combine(baseDir, sqliteBuilder.DataSource));
        }

        var dbDirectory = Path.GetDirectoryName(sqliteBuilder.DataSource);
        if (!string.IsNullOrWhiteSpace(dbDirectory))
        {
            Directory.CreateDirectory(dbDirectory);
        }

        var resolvedConnectionString = sqliteBuilder.ToString();
        builder.Services.AddDbContextFactory<MamsDbContext>(options =>
            options.UseSqlite(resolvedConnectionString));

        // Hosted services (startup tasks)
        builder.Services.AddHostedService<DatabaseInitializerService>();

        // Antiforgery: register service so server can validate tokens in controllers/actions.
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SameSite = SameSiteMode.Lax;
        });

        // Authentication & Authorization (cookie-based + concurrent session enforcement)
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "MAMS.Auth";
                options.LoginPath = "/login";
                options.LogoutPath = "/logout";
                options.AccessDeniedPath = "/accessdenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
                options.SlidingExpiration = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = async context =>
                    {
                        var sessionId = context.Principal?.FindFirstValue(ClaimTypesConstants.SessionId);
                        if (string.IsNullOrWhiteSpace(sessionId))
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                            return;
                        }

                        var sessionService = context.HttpContext.RequestServices
                            .GetRequiredService<IConcurrentSessionService>();
                        var expiresUtc = context.Properties.ExpiresUtc
                            ?? DateTimeOffset.UtcNow.Add(options.ExpireTimeSpan);

                        if (!sessionService.ValidateAndRefreshSession(sessionId, expiresUtc))
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    },
                    OnSigningOut = context =>
                    {
                        var sessionId = context.HttpContext.User?.FindFirstValue(ClaimTypesConstants.SessionId);
                        if (!string.IsNullOrWhiteSpace(sessionId))
                        {
                            var sessionService = context.HttpContext.RequestServices
                                .GetRequiredService<IConcurrentSessionService>();
                            sessionService.RemoveSession(sessionId);
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        // Authorization policies (permissions)
        var authBuilder = builder.Services.AddAuthorizationBuilder();
        foreach (var permission in PermissionsConstants.GetAll())
        {
            authBuilder.AddPolicy(permission, policy =>
            {
                policy.RequireClaim(ClaimTypesConstants.Permission, permission);
            });
        }

        // Application Services
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<IConcurrentSessionService, ConcurrentSessionService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddHttpClient<IBootstrapIconService, BootstrapIconService>();
        builder.Services.AddScoped<IDashboardService, DashboardService>();
        builder.Services.AddScoped<IDepartmentRepresentativeService, DepartmentRepresentativeService>();
        builder.Services.AddScoped<IDepartmentService, DepartmentService>();
        builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
        builder.Services.AddScoped<ILocationService, LocationService>();
        builder.Services.AddScoped<IMedicalAssetService, MedicalAssetService>();
        builder.Services.AddScoped<IServiceTicketService, ServiceTicketService>();
        builder.Services.AddScoped<IUserService, UserService>();

        // Repositories
        builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
        builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        builder.Services.AddScoped<IDepartmentRepresentativeRepository, DepartmentRepresentativeRepository>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<ILocationRepository, LocationRepository>();
        builder.Services.AddScoped<IMedicalAssetRepository, MedicalAssetRepository>();
        builder.Services.AddScoped<IServiceTicketRepository, ServiceTicketRepository>();

        var configuredUrls = builder.Configuration[WebHostDefaults.ServerUrlsKey]
            ?? builder.Configuration["urls"];

        if (string.IsNullOrWhiteSpace(configuredUrls))
        {
            bool enableLanAccess = builder.Configuration.GetValue("MamsSettings:EnableLanAccess", true);
            int lanPort = builder.Configuration.GetValue("MamsSettings:LanPort", MamsLimitsConstants.DefaultLanPort);
            if (lanPort is <= 0 or > 65535)
            {
                lanPort = MamsLimitsConstants.DefaultLanPort;
            }

            configuredUrls = enableLanAccess
                ? $"http://0.0.0.0:{lanPort}"
                : $"http://127.0.0.1:{lanPort}";
            builder.WebHost.UseUrls(configuredUrls);
        }

        var isHttpOnly = !string.IsNullOrWhiteSpace(configuredUrls) &&
            configuredUrls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .All(url => url.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

        var app = builder.Build();

        // Middleware pipeline
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            if (!isHttpOnly)
            {
                app.UseHsts();
            }
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        if (!isHttpOnly)
        {
            app.UseHttpsRedirection();
        }

        // Authentication + Authorization
        app.UseAuthentication();
        app.UseAuthorization();

        // Antiforgery middleware is required when endpoints/components carry antiforgery metadata.
        app.UseAntiforgery();

        // Static assets
        app.MapStaticAssets();

        // Map controllers (Auth endpoints)
        app.MapControllers();

        // Map Blazor components
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        return app;
    }
}
