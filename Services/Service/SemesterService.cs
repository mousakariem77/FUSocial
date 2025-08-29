using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class SemesterService : ISemesterService
{
    private readonly ISemesterRepository _semesterRepository;

    public SemesterService(ISemesterRepository semesterRepository)
    {
        _semesterRepository = semesterRepository;
    }

    public async Task<List<Semester>> GetAllSemestersService()
    {
        try
        {
            var semesters = await _semesterRepository.GetAllSemestersAsync();
            return semesters;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting semester list! {e.Message}");
        }
    }

    public async Task<Semester> GetSemesterByIdService(long semesterId)
    {
        try
        {
            var semester = await _semesterRepository.GetSemesterByIdAsync(semesterId);
            return semester;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding semester by Id! {e.Message}");
        }
    }

    public async Task<Semester> CreateSemesterService(Semester semester)
    {
        try
        {
            var newSemester = await _semesterRepository.CreateSemesterAsync(semester);
            return newSemester;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while creating semester! {e.Message}");
        }
    }

    public async Task<Semester> UpdateSemesterService(Semester semester)
    {
        try
        {
            var updateSemester = await _semesterRepository.UpdateSemesterAsync(semester);
            return updateSemester;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while updating semester! {e.Message}");
        }
    }

    public async Task DeleteSemesterService(long semesterId, long userId)
    {
        try
        {
            await _semesterRepository.DeleteSemesterAsync(semesterId, userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting semester! {e.Message}");
        }
    }

    public async Task<Semester> GetSemesterByNameService(string semesterName)
    {
        try
        {
            var semester = await _semesterRepository.GetSemesterByNameAsync(semesterName);
            return semester;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding semester by name! {e.Message}");
        }
    }

    public async Task<List<Semester>> GetSemestersWithPaginationService(int offset, int limit)
    {
        try
        {
            var semesters = await _semesterRepository.GetSemestersWithPaginationAsync(offset, limit);
            return semesters;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating semester list! {e.Message}");
        }
    }

    public async Task<int> GetTotalSemestersCountService()
    {
        try
        {
            var totalCount = await _semesterRepository.GetTotalSemestersCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total semesters! {e.Message}");
        }
    }

    public async Task<List<Semester>> SearchSemestersAsync(string? keyword, bool? isDeleted)
    {
        try
        {
            var semesters = await _semesterRepository.SearchSemestersAsync(keyword, isDeleted);
            return semesters;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total semesters! {e.Message}");
        }
    }
}