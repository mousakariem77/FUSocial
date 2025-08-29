using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class AdminRepository : IAdminRepository
{
    private readonly FusContext _context;
    private readonly ILogger<AdminRepository> _logger;

    public AdminRepository(FusContext context, ILogger<AdminRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Admin> GetAdminByUsernameAsync(string username)
    {
        try
        {
            return await _context.Admins.SingleOrDefaultAsync(u => u.Username.Equals(username));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving admin by username.");
            return null;
        }
    }

    public async Task<Admin> CreateAdminAccountAsync(Admin admin)
    {
        try
        {
            if (admin == null) return null;

            var adminExists = await _context.Admins.AnyAsync(u => u.Username.Equals(admin.Username));

            if (adminExists) return null;

            await _context.Admins.AddAsync(admin);
            await _context.SaveChangesAsync();
            return admin;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating admin account.");
            return null;
        }
    }

    public async Task<Admin> CreateStaffAccountAsync(Admin admin)
    {
        try
        {
            if (admin == null) return null;

            var adminExists = await _context.Admins.AnyAsync(u => u.Username.Equals(admin.Username));

            if (adminExists) return null;

            await _context.Admins.AddAsync(admin);
            await _context.SaveChangesAsync();

            return admin;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating staff account.");
            return null;
        }
    }

    public async Task<Admin> GetAdminByIdAsync(long id)
    {
        try
        {
            return await _context.Admins.SingleOrDefaultAsync(a => a.AdminId == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving admin by id.");
            return null;
        }
    }

    public async Task ChangePassAsync(int id, string pass)
    {
        try
        {
            var admin = await GetAdminByIdAsync(id);

            if (admin == null)
                throw new KeyNotFoundException("Admin not found!");

            admin.Password = pass;

            _context.Admins.Update(admin);

            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while changing admin password.");
            throw new Exception(e.Message);
        }
    }

    public async Task LoginTimeUpdateAsync(long adminId)
    {
        try
        {
            var admin = await _context.Admins.FindAsync(adminId);
            if (admin != null)
            {
                admin.LoginAt = DateTime.Now;
                _context.Admins.Update(admin);
                await _context.SaveChangesAsync();
            }
            else
            {
                _logger.LogWarning("Admin with ID {UserId} not found for login time update.", adminId);
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating admin login time.");
        }
    }

    public async Task LogoutTimeUpdateAsync(long adminId)
    {
        try
        {
            var admin = await _context.Admins.FindAsync(adminId);
            if (admin != null)
            {
                admin.LogoutAt = DateTime.Now;
                _context.Admins.Update(admin);
                await _context.SaveChangesAsync();
            }
            else
            {
                _logger.LogWarning("Admin with ID {UserId} not found for login time update.", adminId);
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating admin logout time.");
        }
    }

    public async Task<Admin> GetAdminByEmailAsync(string email)
    {
        try
        {
            return await _context.Admins.SingleOrDefaultAsync(u => u.Email.Equals(email));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving user by email.");
            throw new Exception(ex.Message);
        }
    }

    public async Task DeleteStaffAsync(long staffId)
    {
        var staffObj = await _context.Admins.FindAsync(staffId);
        if (staffObj == null) throw new KeyNotFoundException($"Staff with ID {staffId} not found.");

        staffObj.IsActive = false;

        _context.Admins.Update(staffObj);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Admin>> GetAllStaffAsync()
    {
        try
        {
            var staff = _context.Admins
                .ToList();

            return staff;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while retrieving all staff.");
            return new List<Admin>();
        }
    }

    public async Task<Admin> UpdateStaffAsync(Admin admin)
    {
        if (admin == null) throw new ArgumentNullException(nameof(admin), "Staff information cannot be null");

        try
        {
            var existingStaff = await _context.Admins.SingleOrDefaultAsync(u => u.AdminId == admin.AdminId);

            if (existingStaff == null)
                throw new KeyNotFoundException($"Staff not found with UserId: {admin.AdminId}");

            // Update staff information
            existingStaff.FullName = admin.FullName;
            existingStaff.Email = admin.Email;
            existingStaff.Role = admin.Role;
            existingStaff.PhoneNumber = admin.PhoneNumber;
            existingStaff.Gender = admin.Gender;
            existingStaff.ProfilePicture = admin.ProfilePicture;
            existingStaff.Location = admin.Location;
            existingStaff.DateOfBirth = admin.DateOfBirth;
            existingStaff.UpdatedAt = DateTime.Now;

            _context.Entry(existingStaff).State = EntityState.Modified;

            await _context.SaveChangesAsync();

            return existingStaff;
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogError("Data has been changed by another user. Please try again.");
            throw new Exception("Data has been changed by another user. Please try again.");
        }
        catch (DbUpdateException dbEx)
        {
            _logger.LogError(dbEx, "Database update error.");
            throw new Exception($"Error while updating database: {dbEx.Message}");
        }
        catch (Exception e) when (!(e is KeyNotFoundException))
        {
            _logger.LogError(e, "Unexpected error occurred while updating staff.");
            throw new Exception($"Unexpected error: {e.Message}");
        }
    }

    public async Task<List<Admin>> GetAdminsWithPaginationAsync(string? keyword, bool? isActive, string? gender,
        DateOnly? dob, string? role, int offset, int limit)
    {
        var query = _context.Admins.AsQueryable();

        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();
            query = query.Where(a =>
                a.FullName.ToLower().Contains(keyword) ||
                a.Username.ToLower().Contains(keyword) ||
                a.Email.ToLower().Contains(keyword));
        }

        if (isActive.HasValue) query = query.Where(a => a.IsActive == isActive);

        if (!string.IsNullOrEmpty(gender)) query = query.Where(a => a.Gender == gender);

        if (dob.HasValue) query = query.Where(a => a.DateOfBirth == dob);

        if (!string.IsNullOrEmpty(role)) query = query.Where(a => a.Role == role);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalAdminsCountAsync(string? keyword, bool? isActive, string? gender, DateOnly? dob,
        string? role)
    {
        var query = _context.Admins.AsQueryable();

        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();
            query = query.Where(a =>
                a.FullName.ToLower().Contains(keyword) ||
                a.Username.ToLower().Contains(keyword) ||
                a.Email.ToLower().Contains(keyword));
        }

        if (isActive.HasValue) query = query.Where(a => a.IsActive == isActive);

        if (!string.IsNullOrEmpty(gender)) query = query.Where(a => a.Gender == gender);

        if (dob.HasValue) query = query.Where(a => a.DateOfBirth == dob);

        if (!string.IsNullOrEmpty(role)) query = query.Where(a => a.Role == role);

        return await query.CountAsync();
    }

    public async Task<bool> CheckUsernameExistsAsync(string username, long? excludeAdminId = null)
    {
        try
        {
            return await _context.Admins
                .AnyAsync(a =>
                    a.Username == username && (!excludeAdminId.HasValue || a.AdminId != excludeAdminId.Value));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error checking existing username: {Username}", username);
            throw new Exception("Unable to check username.");
        }
    }

    public async Task<bool> CheckEmailExistsAsync(string email, long? excludeAdminId = null)
    {
        try
        {
            return await _context.Admins
                .AnyAsync(a => a.Email == email && (!excludeAdminId.HasValue || a.AdminId != excludeAdminId.Value));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error checking existing email: {Email}", email);
            throw new Exception("Unable to check email.");
        }
    }

    public async Task<bool> CheckPhoneNumberExistsAsync(string phoneNumber, long? excludeAdminId = null)
    {
        try
        {
            return await _context.Admins
                .AnyAsync(a =>
                    a.PhoneNumber == phoneNumber && (!excludeAdminId.HasValue || a.AdminId != excludeAdminId.Value));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error checking existing phone number: {PhoneNumber}", phoneNumber);
            throw new Exception("Unable to check phone number.");
        }
    }

    public async Task<List<Admin>> SearchAdminsAsync(
        DateTime? dateOfBirth = null,
        string? gender = null,
        string? location = null,
        string? role = null,
        bool? isActive = null,
        string? keyword = null) // gộp FullName, Email, PhoneNumber
    {
        try
        {
            var query = _context.Admins.AsQueryable();

            if (dateOfBirth.HasValue)
                query = query.Where(a => a.DateOfBirth == DateOnly.FromDateTime(dateOfBirth.Value));

            if (!string.IsNullOrWhiteSpace(gender)) query = query.Where(a => a.Gender.ToLower() == gender.ToLower());

            if (!string.IsNullOrWhiteSpace(location))
                query = query.Where(a => a.Location.ToLower().Contains(location.ToLower()));

            if (!string.IsNullOrWhiteSpace(role)) query = query.Where(a => a.Role.ToLower() == role.ToLower());

            if (isActive.HasValue) query = query.Where(a => a.IsActive == isActive.Value);

            // 👇 Gộp FullName, Email, PhoneNumber
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.ToLower();
                query = query.Where(a =>
                    a.FullName.ToLower().Contains(keyword) ||
                    a.Email.ToLower().Contains(keyword) ||
                    (a.PhoneNumber != null && a.PhoneNumber.Contains(keyword)));
            }

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while searching admins.");
            return new List<Admin>();
        }
    }
}