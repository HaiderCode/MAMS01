using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Data;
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
/// Preserves local SQLite WAL database + 5-user secure LAN hosting.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        BuildMamsApp(args).Run();
    }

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

        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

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
        builder.Services.AddSingleton<SqlitePragmaConnectionInterceptor>();
        builder.Services.AddDbContextFactory<MamsDbContext>((sp, options) =>
            options.UseSqlite(resolvedConnectionString)
                   .AddInterceptors(sp.GetRequiredService<SqlitePragmaConnectionInterceptor>()));

        builder.Services.AddHostedService<DatabaseInitializerService>();

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SameSite = SameSiteMode.Lax;
        });

        // Cookie authentication + 5-user simultaneous session enforcement
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "MAMS.Auth";
                options.LoginPath = "/login";
                options.LogoutPath = "/logout";
                options.AccessDeniedPath = "/accessdenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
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

        // Granular permission policies (Admin passes all)
        var authBuilder = builder.Services.AddAuthorizationBuilder();
        foreach (var permission in PermissionsConstants.GetAll())
        {
            authBuilder.AddPolicy(permission, policy => policy.RequireAssertion(ctx =>
                ctx.User.Identity is { IsAuthenticated: true } &&
                ctx.User.HasClaim(ClaimTypesConstants.IsActive, "true") &&
                ctx.User.HasClaim(ClaimTypesConstants.IsApproved, "true") &&
                (ctx.User.IsInRole(RolesConstants.Admin) ||
                 ctx.User.HasClaim(ClaimTypesConstants.Permission, permission))));
        }

        // Application Services
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<IConcurrentSessionService, ConcurrentSessionService>();
        builder.Services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IUserApprovalService, UserApprovalService>();
        builder.Services.AddScoped<ILocationService, LocationService>();
        builder.Services.AddScoped<IAssetService, AssetService>();
        builder.Services.AddScoped<ITicketService, TicketService>();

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

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapControllers();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        return app;
    }
}
