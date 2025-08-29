using Models;

namespace Services.IService;

public interface ISemesterService
{
    Task<List<Semester>> GetAllSemestersService();

    Task<Semester> GetSemesterByIdService(long semesterId);

    Task<Semester> CreateSemesterService(Semester semester);

    Task<Semester> UpdateSemesterService(Semester semester);

    Task DeleteSemesterService(long semesterId, long userId);
    Task<Semester> GetSemesterByNameService(string name);
    Task<List<Semester>> GetSemestersWithPaginationService(int offset, int limit);
    Task<int> GetTotalSemestersCountService();

    Task<List<Semester>> SearchSemestersAsync(string? keyword, bool? isDeleted);
}