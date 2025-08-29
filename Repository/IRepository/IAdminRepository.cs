using Models;

namespace Repository.IRepository;

public interface IAdminRepository
{
    Task<Admin> GetAdminByUsernameAsync(string username);

    Task<Admin> GetAdminByEmailAsync(string email);

    Task ChangePassAsync(int id, string pass);

    Task LoginTimeUpdateAsync(long adminId);
    Task LogoutTimeUpdateAsync(long adminId);

    Task<Admin> CreateAdminAccountAsync(Admin admin);

    Task<Admin> CreateStaffAccountAsync(Admin admin);

    Task<Admin> GetAdminByIdAsync(long id);

    Task DeleteStaffAsync(long staffId);

    Task<List<Admin>> GetAllStaffAsync();

    Task<Admin> UpdateStaffAsync(Admin admin);

    Task<List<Admin>> GetAdminsWithPaginationAsync(string? keyword, bool? isActive, string? gender, DateOnly? dob,
        string? role, int offset, int limit);

    Task<int> GetTotalAdminsCountAsync(string? keyword, bool? isActive, string? gender, DateOnly? dob, string? role);
    Task<bool> CheckUsernameExistsAsync(string username, long? excludeAdminId = null);
    Task<bool> CheckEmailExistsAsync(string email, long? excludeAdminId = null);
    Task<bool> CheckPhoneNumberExistsAsync(string phoneNumber, long? excludeAdminId = null);

    Task<List<Admin>> SearchAdminsAsync(
        DateTime? dateOfBirth = null,
        string? gender = null,
        string? location = null,
        string? role = null,
        bool? isActive = null,
        string? keyword = null);
}