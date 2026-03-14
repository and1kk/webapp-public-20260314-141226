using System.Collections.Concurrent;

namespace WebApiP33.Services;

public sealed class PresenceTracker
{
    private readonly ConcurrentDictionary<string, HashSet<string>> _connections = new();

    public bool UserConnected(string userId, string connectionId)
    {
        var isOnline = false;
        var set = _connections.GetOrAdd(userId, _ => []);

        lock (set)
        {
            set.Add(connectionId);
            if (set.Count == 1)
            {
                isOnline = true;
            }
        }

        return isOnline;
    }

    public bool UserDisconnected(string userId, string connectionId)
    {
        if (!_connections.TryGetValue(userId, out var set))
        {
            return false;
        }

        var wentOffline = false;
        lock (set)
        {
            set.Remove(connectionId);
            if (set.Count == 0)
            {
                wentOffline = _connections.TryRemove(userId, out _);
            }
        }

        return wentOffline;
    }

    public IReadOnlyCollection<string> GetOnlineUserIds()
    {
        return _connections.Keys.ToList();
    }

    public bool IsOnline(string userId)
    {
        return _connections.ContainsKey(userId);
    }
}
