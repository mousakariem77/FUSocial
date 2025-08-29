using Models;

namespace Services.IService;

public interface IMajorService
{
    Task<List<Major>> GetAllMajorsService();

    Task<Major> GetMajorByIdService(long majorId);

    Task<Major> CreateMajorService(Major major);

    Task<Major> UpdateMajorService(Major major);
    Task DeleteMajorService(long majorId, long userId);
    Task<Major> GetMajorByNameService(string name);
    Task<List<Major>> GetMajorsWithPaginationService(int offset, int limit);
    Task<int> GetTotalMajorsCountService();

    Task DeleteMajorService(long majorId, long? userId);

    Task<List<Major>> SearchAndFilterMajorsService(string? searchTerm, bool? isDeleted);
}