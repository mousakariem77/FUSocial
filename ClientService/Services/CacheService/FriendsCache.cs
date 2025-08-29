using System.Collections.Concurrent;
using ClientService.DTO;

namespace ClientService.Services.CacheService;

public class FriendsCache : IFriendsCache
{
    private static readonly ConcurrentDictionary<int, List<MyFriendDTO>> _userFriends = new();
    private static readonly ConcurrentDictionary<int, DateTime> _loadedTime = new();
    private readonly ILogger<FriendsCache> _logger;

    public FriendsCache(ILogger<FriendsCache> logger)
    {
        _logger = logger;
    }

    public async Task<List<MyFriendDTO>> GetFriendsAsync(int userId)
    {
        if (_userFriends.TryGetValue(userId, out var cachedFriends)) return cachedFriends;

        return new List<MyFriendDTO>();
    }

    public async Task SetFriendsAsync(int userId, List<MyFriendDTO> friends)
    {
        if (friends == null)
        {
            _logger.LogWarning($"[FriendsCache] Attempted to cache null friends list for user {userId}");
            return;
        }

        _userFriends[userId] = friends;
        _loadedTime[userId] = DateTime.Now;

        _logger.LogInformation($"[FriendsCache] Cached {friends.Count} friends for user {userId}");
    }

    public async Task<bool> HasCachedFriends(int userId)
    {
        return _userFriends.ContainsKey(userId);
    }

    public async Task<bool> IsCacheExpired(int userId, TimeSpan expiration)
    {
        if (!_loadedTime.TryGetValue(userId, out var loadTime))
            return true;

        return DateTime.Now - loadTime > expiration;
    }

    public async Task ClearFriends(int userId)
    {
        var removed = _userFriends.TryRemove(userId, out var removedFriends);
        _loadedTime.TryRemove(userId, out _);

        if (removed && removedFriends != null)
            _logger.LogInformation($"[FriendsCache] Cleared {removedFriends.Count} friends for user {userId}");
    }

    public async Task ClearAllCache()
    {
        var clearedCount = _userFriends.Count;
        _userFriends.Clear();
        _loadedTime.Clear();

        _logger.LogInformation($"[FriendsCache] Cleared ALL cache - {clearedCount} users");
    }

    public Dictionary<int, int> GetCacheStats()
    {
        return _userFriends.ToDictionary(kv => kv.Key, kv => kv.Value.Count);
    }

    public Dictionary<int, List<string>> GetDetailedCacheStats()
    {
        return _userFriends.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.Select(f => f.FullName).ToList()
        );
    }
}