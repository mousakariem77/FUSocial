using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class MajorService : IMajorService
{
    private readonly IMajorRepository _majorRepository;

    public MajorService(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<List<Major>> GetAllMajorsService()
    {
        try
        {
            var majors = await _majorRepository.GetAllMajorsAsync();
            return majors;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting major list! {e.Message}");
        }
    }

    public async Task<Major> GetMajorByIdService(long majorId)
    {
        try
        {
            var major = await _majorRepository.GetMajorByIdAsync(majorId);
            return major;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding major by Id! {e.Message}");
        }
    }

    public async Task<Major> CreateMajorService(Major major)
    {
        try
        {
            var newMajor = await _majorRepository.CreateMajorAsync(major);
            return newMajor;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while creating major! {e.Message}");
        }
    }

    public async Task<Major> UpdateMajorService(Major major)
    {
        try
        {
            var updateMajor = await _majorRepository.UpdateMajorAsync(major);
            return updateMajor;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while updating major! {e.Message}");
        }
    }

    public async Task DeleteMajorService(long majorId, long userId)
    {
        try
        {
            await _majorRepository.DeleteMajorAsync(majorId, userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting major! {e.Message}");
        }
    }

    public async Task<Major> GetMajorByNameService(string majorName)
    {
        try
        {
            var major = await _majorRepository.GetMajorByNameAsync(majorName);
            return major;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while finding major by name! {e.Message}");
        }
    }

    public async Task<List<Major>> GetMajorsWithPaginationService(int offset, int limit)
    {
        try
        {
            var majors = await _majorRepository.GetMajorsWithPaginationAsync(offset, limit);
            return majors;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating major list! {e.Message}");
        }
    }

    public async Task<int> GetTotalMajorsCountService()
    {
        try
        {
            var totalCount = await _majorRepository.GetTotalMajorsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total majors! {e.Message}");
        }
    }

    public async Task DeleteMajorService(long majorId, long? userId)
    {
        try
        {
            if (!userId.HasValue) throw new ArgumentException("User ID is required to delete a major.");

            await _majorRepository.DeleteMajorAsync(majorId, userId.Value);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while deleting major! {e.Message}");
        }
    }

    public async Task<List<Major>> SearchAndFilterMajorsService(string? searchTerm, bool? isDeleted)
    {
        try
        {
            var majors = await _majorRepository.SearchAndFilterMajorsAsync(searchTerm, isDeleted);
            return majors;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while searching and filtering majors! {e.Message}");
        }
    }
}