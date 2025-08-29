using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class CampusService : ICampusService
{
    private readonly ICampusRepository _campusRepository;

    public CampusService(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<List<Campus>> GetAllCampusesService()
    {
        try
        {
            var campuses = await _campusRepository.GetAllCampusesAsync();
            return campuses;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting campus list! {e.Message}");
        }
    }

    public async Task<Campus> GetCampusByIdService(long campusId)
    {
        try
        {
            var campus = await _campusRepository.GetCampusByIdAsync(campusId);
            return campus;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding campus by Id! {e.Message}");
        }
    }

    public async Task<Campus> CreateCampusService(Campus campus)
    {
        try
        {
            var newCampus = await _campusRepository.CreateCampusAsync(campus);
            return newCampus;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while creating campus! {e.Message}");
        }
    }

    public async Task<Campus> UpdateCampusService(Campus campus)
    {
        try
        {
            var updateCampus = await _campusRepository.UpdateCampusAsync(campus);
            return updateCampus;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while updating campus! {e.Message}");
        }
    }

    public async Task DeleteCampusService(long campusId, long userId)
    {
        try
        {
            await _campusRepository.DeleteCampusAsync(campusId, userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting campus! {e.Message}");
        }
    }

    public async Task<Campus> GetCampusByNameService(string campusName)
    {
        try
        {
            var campus = await _campusRepository.GetCampusByNameAsync(campusName);
            return campus;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding campus by name! {e.Message}");
        }
    }

    public async Task<List<Campus>> GetCampusesWithPaginationService(int offset, int limit)
    {
        try
        {
            var campuses = await _campusRepository.GetCampusesWithPaginationAsync(offset, limit);
            return campuses;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating campus list! {e.Message}");
        }
    }

    public async Task<int> GetTotalCampusesCountService()
    {
        try
        {
            var totalCount = await _campusRepository.GetTotalCampusesCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total campuses! {e.Message}");
        }
    }

    public async Task<List<Campus>> SearchCampusesService(string keyword, bool? isDeleted)
    {
        try
        {
            var campuses = await _campusRepository.SearchCampusesAsync(keyword, isDeleted);
            return campuses;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while searching campuses! {e.Message}");
        }
    }
}