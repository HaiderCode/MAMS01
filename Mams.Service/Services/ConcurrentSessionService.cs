using Mams.Core.Constants;
using Mams.Service.Interfaces;

using Microsoft.Extensions.Configuration;

namespace Mams.Service.Services;

/// <summary>
/// Thread-safe singleton service that tracks active authenticated sessions up to the configured limit.
/// </summary>
public sealed class ConcurrentSessionService : IConcurrentSessionService
{
    private sealed class SessionEntry
    {
        public int UserId { get; init; }
        public string Email { get; init; } = string.Empty;
        public DateTimeOffset ExpiresAtUtc { get; set; }
    }

    private readonly Lock _lock = new();
    private readonly Dictionary<string, SessionEntry> _sessions = new(StringComparer.Ordinal);

    public int MaxConcurrentSessions { get; }

    public ConcurrentSessionService(IConfiguration configuration)
    {
        var configured = configuration.GetValue<int?>("MamsSettings:MaxConcurrentSessions")
            ?? MamsLimitsConstants.DefaultMaxConcurrentSessions;
        MaxConcurrentSessions = Math.Clamp(configured, 1, MamsLimitsConstants.DefaultMaxConcurrentSessions);
    }

    public int ActiveSessionCount
    {
        get
        {
            lock (_lock)
            {
                PurgeExpiredLocked(DateTimeOffset.UtcNow);
                return _sessions.Count;
            }
        }
    }

    public bool TryRegisterSession(int userId, string email, DateTimeOffset expiresAtUtc, out string sessionId)
    {
        lock (_lock)
        {
            PurgeExpiredLocked(DateTimeOffset.UtcNow);

            if (_sessions.Count >= MaxConcurrentSessions)
            {
                sessionId = string.Empty;
                return false;
            }

            sessionId = Guid.NewGuid().ToString("N");
            _sessions[sessionId] = new SessionEntry
            {
                UserId = userId,
                Email = email,
                ExpiresAtUtc = expiresAtUtc
            };
            return true;
        }
    }

    public bool ValidateAndRefreshSession(string sessionId, DateTimeOffset newExpiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return false;

        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            PurgeExpiredLocked(now);

            if (_sessions.TryGetValue(sessionId, out var entry) && entry.ExpiresAtUtc > now)
            {
                entry.ExpiresAtUtc = newExpiresAtUtc;
                return true;
            }

            return false;
        }
    }

    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return;

        lock (_lock)
        {
            _sessions.Remove(sessionId);
        }
    }

    private void PurgeExpiredLocked(DateTimeOffset now)
    {
        List<string>? expiredKeys = null;
        foreach (var kvp in _sessions)
        {
            if (kvp.Value.ExpiresAtUtc <= now)
            {
                expiredKeys ??= [];
                expiredKeys.Add(kvp.Key);
            }
        }

        if (expiredKeys is not null)
        {
            foreach (var key in expiredKeys)
            {
                _sessions.Remove(key);
            }
        }
    }
}
