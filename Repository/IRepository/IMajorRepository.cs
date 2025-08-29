using Models;

namespace Library.Repository.Interface;

public interface IMajorRepository
{
    Task<List<Major>> GetAllMajorsAsync();
    Task<Major> GetMajorByIdAsync(long majorId);
    Task<Major> CreateMajorAsync(Major major);
    Task<Major> UpdateMajorAsync(Major major);
    Task DeleteMajorAsync(long majorId, long userId);
    Task<Major> GetMajorByNameAsync(string name);
    Task<List<Major>> GetMajorsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalMajorsCountAsync();

    Task<List<Major>> SearchAndFilterMajorsAsync(string? searchTerm, bool? isDeleted);
}