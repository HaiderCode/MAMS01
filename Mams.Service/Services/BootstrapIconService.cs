// BootstrapIconService.cs
using Mams.Service.Interfaces;

using Microsoft.AspNetCore.Hosting;

using System.Text.RegularExpressions;

namespace Mams.Service.Services;

/// <summary>
/// Provides functionality to retrieve Bootstrap icon class names from local static assets with an embedded fallback.
/// </summary>
public class BootstrapIconService(HttpClient httpClient, IWebHostEnvironment? env = null) : IBootstrapIconService
{
    private static List<string>? _cachedIcons;

    private static readonly List<string> FallbackIcons =
    [
        "bi-activity", "bi-archive", "bi-award", "bi-bandaid", "bi-bar-chart",
        "bi-bell", "bi-box-seam", "bi-building", "bi-calendar-check", "bi-capsule",
        "bi-card-checklist", "bi-check-circle", "bi-clipboard2-pulse", "bi-cpu",
        "bi-diagram-3", "bi-exclamation-triangle", "bi-file-earmark-medical",
        "bi-gear", "bi-geo-alt", "bi-heart-pulse", "bi-hospital", "bi-house",
        "bi-info-circle", "bi-key", "bi-layers", "bi-list-check", "bi-lock",
        "bi-pencil", "bi-people", "bi-person-badge", "bi-plus-circle", "bi-search",
        "bi-shield-check", "bi-shield-lock", "bi-sliders", "bi-speedometer2",
        "bi-ticket-detailed", "bi-tools", "bi-trash", "bi-wrench-adjustable"
    ];

    /// <inheritdoc />
    public async Task<List<string>> GetAllIconsAsync()
    {
        if (_cachedIcons is { Count: > 0 }) return _cachedIcons;

        string? css = null;

        var candidatePaths = new[]
        {
            env?.WebRootPath is not null ? Path.Combine(env.WebRootPath, "lib", "bootstrap-icons", "bootstrap-icons.min.css") : null,
            env?.WebRootPath is not null ? Path.Combine(env.WebRootPath, "lib", "bootstrap-icons", "bootstrap-icons.css") : null,
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "lib", "bootstrap-icons", "bootstrap-icons.min.css"),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "lib", "bootstrap-icons", "bootstrap-icons.min.css")
        };

        foreach (var path in candidatePaths)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                css = await File.ReadAllTextAsync(path);
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(css))
        {
            try
            {
                css = await httpClient.GetStringAsync("https://cdn.jsdelivr.net/npm/bootstrap-icons@1.13.1/font/bootstrap-icons.css");
            }
            catch
            {
                // Offline fallback below
            }
        }

        if (!string.IsNullOrWhiteSpace(css))
        {
            MatchCollection matches = Regex.Matches(css, @"\.bi-([a-z0-9-]+)");
            var parsed = matches
                .Select(m => "bi-" + m.Groups[1].Value)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            if (parsed.Count > 0)
            {
                _cachedIcons = parsed;
                return _cachedIcons;
            }
        }

        _cachedIcons = [.. FallbackIcons];
        return _cachedIcons;
    }

    /// <inheritdoc />
    public async Task<List<string>> GetIconsChunkAsync(int skip, int take)
    {
        List<string> all = await GetAllIconsAsync();
        return [.. all.Skip(skip).Take(take)];
    }
}
