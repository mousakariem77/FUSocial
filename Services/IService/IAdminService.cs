using Models;

namespace Services.IService;

public interface IAdminService
{
    Task<Admin> CreateStaffService(Admin staff);

    Task<Admin> UpdateStaffService(Admin staff);

    Task DeleteStaffService(long staffId);

    Task<List<Admin>> GetAllStaffsService();

    Task<Admin> GetStaffByIdService(long staffId);

    Task ChangePassService(int id, string password);

    Task<List<Admin>> GetStaffsWithPaginationService(string? keyword, bool? isActive, string? gender, DateOnly? dob,
        string? role, int offset, int limit);

    Task<int> GetTotalStaffsCountService(string? keyword, bool? isActive, string? gender, DateOnly? dob, string? role);
    Task<bool> CheckUsernameExistsService(string username, long? excludeAdminId = null);
    Task<bool> CheckEmailExistsService(string email, long? excludeAdminId = null);
    Task<bool> CheckPhoneNumberExistsService(string phoneNumber, long? excludeAdminId = null);

    Task<List<Admin>> SearchAdminsAsync(
        DateTime? dateOfBirth = null,
        string? gender = null,
        string? location = null,
        string? role = null,
        bool? isActive = null,
        string? keyword = null);
}