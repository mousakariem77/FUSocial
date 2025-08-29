using ClientService.DTO;

namespace ClientService.Services.CacheService;

public interface IFriendsCache
{
    Task<List<MyFriendDTO>> GetFriendsAsync(int userId);
    Task SetFriendsAsync(int userId, List<MyFriendDTO> friends);
    Task<bool> HasCachedFriends(int userId);
    Task<bool> IsCacheExpired(int userId, TimeSpan expiration);
    Task ClearFriends(int userId);
    Task ClearAllCache();
    Dictionary<int, int> GetCacheStats();
    Dictionary<int, List<string>> GetDetailedCacheStats();
}