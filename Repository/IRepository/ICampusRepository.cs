using Models;

namespace Library.Repository.Interface;

public interface ICampusRepository
{
    Task<List<Campus>> GetAllCampusesAsync();
    Task<Campus> GetCampusByIdAsync(long campusId);
    Task<Campus> CreateCampusAsync(Campus campus);
    Task<Campus> UpdateCampusAsync(Campus campus);
    Task DeleteCampusAsync(long campusId, long userId);
    Task<Campus> GetCampusByNameAsync(string name);
    Task<List<Campus>> GetCampusesWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalCampusesCountAsync();

    Task<List<Campus>> SearchCampusesAsync(string? keyword, bool? isDeleted);
}