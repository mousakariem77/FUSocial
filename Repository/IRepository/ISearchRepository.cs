using Models;

namespace Library.Repository.Interface;

public interface ISearchRepository
{
    Task<(List<User> Users, List<Group> Groups, List<Post> Posts)> SearchAllAsync(string searchTerm, int currentUserId);
    Task<List<User>> SearchUsersAsync(string searchTerm, int currentUserId, int page = 1, int pageSize = 10);
    Task<List<Group>> SearchGroupsAsync(string searchTerm, int page = 1, int pageSize = 10);
    Task<List<Post>> SearchPostsAsync(string searchTerm, int page = 1, int pageSize = 10);
}