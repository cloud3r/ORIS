using System.Collections.Concurrent;
using CustomHttpServer.Framework.Authentication.Interfaces;

namespace CustomHttpServer.Framework.Authentication;

public sealed class UserSessionService : IUserSessionService
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();

    private readonly TimeSpan _sessionLifetime;

    public UserSessionService(TimeSpan? sessionLifetime = null)
    {
        _sessionLifetime = sessionLifetime ?? TimeSpan.FromMinutes(30);

        if (_sessionLifetime <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(sessionLifetime));
    }

    public string CreateSession(int userId)
    {
        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId));

        string sessionId = Guid.NewGuid().ToString("N");

        var session = new SessionInfo(
            userId,
            DateTimeOffset.UtcNow.Add(_sessionLifetime));

        if (!_sessions.TryAdd(sessionId, session))
        {
            throw new InvalidOperationException(
                "Не удалось создать пользовательский сеанс.");
        }

        return sessionId;
    }

    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return null;

        if (!_sessions.TryGetValue(sessionId, out SessionInfo? session))
            return null;

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return;

        _sessions.TryRemove(sessionId, out _);
    }

    private sealed record SessionInfo(
        int UserId,
        DateTimeOffset ExpiresAt);
}