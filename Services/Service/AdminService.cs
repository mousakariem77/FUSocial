using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class AdminService : IAdminService
{
    private readonly IAdminRepository _adminRepository;
    private readonly ILogger<AdminService> _logger;
    private readonly IPasswordService _passwordService;

    public AdminService(IAdminRepository adminRepository, ILogger<AdminService> logger,
        IPasswordService passwordService)
    {
        _adminRepository = adminRepository;
        _logger = logger;
        _passwordService = passwordService;
    }

    public async Task<Admin> CreateStaffService(Admin staff)
    {
        try
        {
            var checkStaff = await _adminRepository.GetAdminByUsernameAsync(staff.Username);
            if (checkStaff != null)
            {
                _logger.LogWarning("Attempt to create staff failed. Staff with username {Username} already exists.",
                    staff.Username);
                throw new Exception("Staff already exists");
            }

            var hashedPassword = _passwordService.HashPassword(staff.Password);
            staff.Password = hashedPassword;
            var newStaff = await _adminRepository.CreateStaffAccountAsync(staff);
            if (newStaff == null)
            {
                _logger.LogError("Error creating staff account for {Username}.", staff.Username);
                throw new Exception("Error creating staff");
            }

            return newStaff;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while creating staff.");
            throw new Exception(e.Message);
        }
    }

    public async Task DeleteStaffService(long staffId)
    {
        try
        {
            var checkStaff = await _adminRepository.GetAdminByIdAsync(staffId);
            if (checkStaff == null)
            {
                _logger.LogWarning("Staff with ID {StaffId} not found for deletion.", staffId);
                throw new Exception("No staff found!");
            }

            await _adminRepository.DeleteStaffAsync(staffId);
            _logger.LogInformation("Staff with ID {StaffId} has been successfully deleted.", staffId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while deleting staff with ID {StaffId}.", staffId);
            throw new Exception(e.Message);
        }
    }

    public async Task<List<Admin>> GetAllStaffsService()
    {
        try
        {
            var list = await _adminRepository.GetAllStaffAsync();
            if (list.Count == 0) _logger.LogInformation("No staff found.");
            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in GetAllStaffAsync.");
            throw new Exception($"Error in GetAllStaffAsync: {e.Message}", e);
        }
    }

    public async Task<Admin> GetStaffByIdService(long staffId)
    {
        try
        {
            var staff = await _adminRepository.GetAdminByIdAsync(staffId);
            if (staff == null) _logger.LogWarning("Staff with ID {StaffId} not found.", staffId);
            return staff;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while retrieving staff with ID {StaffId}.", staffId);
            throw new Exception($"Error when finding staff by Id: {e.Message}");
        }
    }

    public async Task ChangePassService(int id, string password)
    {
        try
        {
            var user = await _adminRepository.GetAdminByIdAsync(id);
            if (user == null)
            {
                _logger.LogWarning("Admin with ID {AdminId} not found while updating password.", id);
                throw new KeyNotFoundException($"Admin with ID {id} not found.");
            }

            // Mã hóa mật khẩu mới
            password = _passwordService.HashPassword(password);
            await _adminRepository.ChangePassAsync(id, password);
            _logger.LogInformation("Password for admin with ID {AdminId} has been updated successfully.", id);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "Admin with ID {AdminId} not found while updating password.", id);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while updating the password for admin with ID {AdminId}.", id);
            throw;
        }
    }

    public async Task<Admin> UpdateStaffService(Admin staff)
    {
        if (staff == null)
            throw new ArgumentNullException(nameof(staff), "Staff information cannot be null");

        try
        {
            var staffUpdate = await _adminRepository.UpdateStaffAsync(staff);
            _logger.LogInformation("Staff with ID {StaffId} updated successfully.", staff.AdminId);
            return staffUpdate;
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogWarning(e, "Staff with ID {StaffId} not found for update.", staff.AdminId);
            throw;
        }
        catch (ArgumentException e)
        {
            _logger.LogWarning(e, "Invalid argument while updating staff with ID {StaffId}.", staff.AdminId);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while updating staff with ID {StaffId}.", staff.AdminId);
            throw new Exception($"Cannot update staff information: {e.Message}");
        }
    }

    public async Task<List<Admin>> GetStaffsWithPaginationService(string? keyword, bool? isActive, string? gender,
        DateOnly? dob, string? role, int offset, int limit)
    {
        try
        {
            return await _adminRepository.GetAdminsWithPaginationAsync(keyword, isActive, gender, dob, role, offset,
                limit);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating staff list! {e.Message}");
        }
    }

    public async Task<int> GetTotalStaffsCountService(string? keyword, bool? isActive, string? gender, DateOnly? dob,
        string? role)
    {
        try
        {
            return await _adminRepository.GetTotalAdminsCountAsync(keyword, isActive, gender, dob, role);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total staff! {e.Message}");
        }
    }

    public async Task<bool> CheckUsernameExistsService(string username, long? excludeAdminId = null)
    {
        try
        {
            return await _adminRepository.CheckUsernameExistsAsync(username, excludeAdminId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to check if username is taken: {Username}", username);
            throw;
        }
    }

    public async Task<bool> CheckEmailExistsService(string email, long? excludeAdminId = null)
    {
        try
        {
            return await _adminRepository.CheckEmailExistsAsync(email, excludeAdminId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to check if email is taken: {Email}", email);
            throw;
        }
    }

    public async Task<bool> CheckPhoneNumberExistsService(string phoneNumber, long? excludeAdminId = null)
    {
        try
        {
            return await _adminRepository.CheckPhoneNumberExistsAsync(phoneNumber, excludeAdminId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to check if phone number is taken: {PhoneNumber}", phoneNumber);
            throw;
        }
    }

    public async Task<List<Admin>> SearchAdminsAsync(
        DateTime? dateOfBirth = null,
        string? gender = null,
        string? location = null,
        string? role = null,
        bool? isActive = null,
        string? keyword = null)
    {
        try
        {
            return await _adminRepository.SearchAdminsAsync(
                dateOfBirth, gender, location, role, isActive, keyword);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred in AdminService.SearchAdminsAsync");
            return new List<Admin>();
        }
    }
}