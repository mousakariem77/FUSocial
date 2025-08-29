using Models;

namespace Library.Repository.Interface;

public interface ISemesterRepository
{
    Task<List<Semester>> GetAllSemestersAsync();
    Task<Semester> GetSemesterByIdAsync(long semesterId);
    Task<Semester> CreateSemesterAsync(Semester semester);
    Task<Semester> UpdateSemesterAsync(Semester semester);
    Task DeleteSemesterAsync(long semesterId, long userId);
    Task<Semester> GetSemesterByNameAsync(string name);
    Task<List<Semester>> GetSemestersWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalSemestersCountAsync();

    Task<List<Semester>> SearchSemestersAsync(string? keyword, bool? isDeleted);
}