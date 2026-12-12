namespace Mams.Service.Interfaces;

/// <summary>
/// Tracks active authenticated user sessions to enforce simultaneous user limits.
/// </summary>
public interface IConcurrentSessionService
{
    int MaxConcurrentSessions { get; }
    int ActiveSessionCount { get; }

    bool TryRegisterSession(int userId, string email, DateTimeOffset expiresAtUtc, out string sessionId);
    bool ValidateAndRefreshSession(string sessionId, DateTimeOffset newExpiresAtUtc);
    void RemoveSession(string? sessionId);
}
