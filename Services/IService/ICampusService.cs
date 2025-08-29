using Models;

namespace Services.IService;

public interface ICampusService
{
    Task<List<Campus>> GetAllCampusesService();

    Task<Campus> GetCampusByIdService(long campusId);

    Task<Campus> CreateCampusService(Campus campus);

    Task<Campus> UpdateCampusService(Campus campus);
    Task DeleteCampusService(long campusId, long userId);
    Task<Campus> GetCampusByNameService(string name);
    Task<List<Campus>> GetCampusesWithPaginationService(int offset, int limit);
    Task<int> GetTotalCampusesCountService();

    Task<List<Campus>> SearchCampusesService(string keyword, bool? isDeleted);
}