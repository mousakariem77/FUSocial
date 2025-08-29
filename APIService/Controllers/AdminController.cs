using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("/api/[controller]")]
public class AdminController : Controller
{
    private readonly IAdminService _adminService;
    private readonly FileService _fileService;
    private readonly ILogger<AdminController> _logger;
    private readonly TokenService _tokenService;

    public AdminController(IAdminService adminService, ILogger<AdminController> logger, FileService fileService,
        TokenService tokenService)
    {
        _adminService = adminService;
        _logger = logger;
        _fileService = fileService;
        _tokenService = tokenService;
    }

    private int? GetTokenFromHeader()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            var currentUserId = _tokenService.GetIdFromToken(token);

            _logger.LogInformation("Extracted user ID from token: {UserId}", currentUserId);
            return currentUserId;
        }

        _logger.LogWarning("Authorization header missing or invalid.");
        return null;
    }

    [HttpPut("change_password")]
    public async Task<ActionResult> ChangePassword([FromBody] string newPass)
    {
        var adminId = GetTokenFromHeader();

        if (adminId == null)
        {
            _logger.LogWarning("Password change failed: Unauthorized.");
            return Unauthorized("Unauthorized.");
        }

        await _adminService.ChangePassService(adminId.Value, newPass);
        _logger.LogInformation("Password changed for user ID: {UserId}", adminId);

        return Ok(new ResponseDTO<string>
        {
            Result = newPass,
            Message = "Password changed successfully!",
            IsSuccess = true
        });
    }

    [HttpPost("create_staff")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult> CreateStaff([FromForm] StaffDTO staff)
    {
        if (staff == null)
        {
            _logger.LogWarning("CreateStaff failed: Missing staff data.");
            return BadRequest(new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Invalid staff request!",
                IsSuccess = false
            });
        }

        try
        {
            if (await _adminService.CheckUsernameExistsService(staff.Username))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Username already exists. Please choose another.",
                    IsSuccess = false
                });
            if (await _adminService.CheckEmailExistsService(staff.Email))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Email already exists. Please use another.",
                    IsSuccess = false
                });
            if (await _adminService.CheckPhoneNumberExistsService(staff.PhoneNumber))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Phone number already exists. Please use another.",
                    IsSuccess = false
                });

            var img = await _fileService.UploadImageAsync(staff.File);

            var allowedRoles = new[] { "Staff_Event", "Staff_Content", "Admin" };
            var role = string.IsNullOrEmpty(staff.Role) ? "Admin" : staff.Role.Trim();

            if (!allowedRoles.Contains(role))
            {
                _logger.LogWarning("Invalid role provided: {Role}", role);
                return BadRequest(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = $"Invalid Role: {role}. Allowed values: {string.Join(", ", allowedRoles)}",
                    IsSuccess = false
                });
            }

            var newStaff = new Admin
            {
                FullName = staff.FullName,
                Username = staff.Username,
                Password = staff.Password,
                Email = staff.Email,
                PhoneNumber = staff.PhoneNumber,
                DateOfBirth = staff.DateOfBirth,
                Gender = staff.Gender,
                Location = staff.Location,
                ProfilePicture = img,
                Role = role,
                Permissions = staff.Permissions,
                IsActive = staff.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            await _adminService.CreateStaffService(newStaff);

            _logger.LogInformation("Staff creation successful: {Username}", newStaff.Username);

            return Ok(new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Staff created successfully!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while creating staff.");
            return StatusCode(500, new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Internal server error while creating staff.",
                IsSuccess = false
            });
        }
    }


    [HttpDelete]
    public async Task<ActionResult> Delete([FromQuery] long staffId)
    {
        try
        {
            await _adminService.DeleteStaffService(staffId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Staff deleted successfully"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error while deleting staff with ID {staffId}");
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }


    [HttpGet]
    public async Task<ActionResult> GetAllStaffs()
    {
        try
        {
            var staffs = await _adminService.GetAllStaffsService();
            var staffDTOs = staffs.Select(staff => new StaffDTO
            {
                AdminId = staff.AdminId,
                FullName = staff.FullName,
                PhoneNumber = staff.PhoneNumber,
                Email = staff.Email,
                Username = staff.Username,
                Password = staff.Password,
                DateOfBirth = staff.DateOfBirth,
                Gender = staff.Gender,
                Location = staff.Location,
                ProfilePicture = staff.ProfilePicture,
                Role = staff.Role,
                Permissions = staff.Permissions,
                IsActive = staff.IsActive,
                CreatedAt = staff.CreatedAt
            }).ToList();

            _logger.LogInformation("Fetched {Count} staffs", staffDTOs.Count);

            return Ok(new ResponseDTO<List<StaffDTO>>
            {
                Result = staffDTOs,
                Message = "Get all staffs successfully!",
                IsSuccess = true
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while getting all staffs.");
            return BadRequest(new ResponseDTO<List<StaffDTO>>
            {
                Result = new List<StaffDTO>(),
                Message = "Error getting all staffs!",
                IsSuccess = false
            });
        }
    }

    //Dùng để phân trang
    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllStaffsPagination(
        [FromQuery] string? keyword = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? gender = null,
        [FromQuery] DateOnly? dob = null,
        [FromQuery] string? role = null,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10)
    {
        try
        {
            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var staffs =
                await _adminService.GetStaffsWithPaginationService(keyword, isActive, gender, dob, role, offset, limit);
            var totalItems = await _adminService.GetTotalStaffsCountService(keyword, isActive, gender, dob, role);

            var staffDTOs = staffs.Select(staff => new StaffDTO
            {
                AdminId = Convert.ToInt32(staff.AdminId),
                FullName = staff.FullName,
                PhoneNumber = staff.PhoneNumber,
                Email = staff.Email,
                Username = staff.Username,
                Password = staff.Password,
                DateOfBirth = staff.DateOfBirth,
                Gender = staff.Gender,
                Location = staff.Location,
                ProfilePicture = staff.ProfilePicture,
                Role = staff.Role,
                Permissions = staff.Permissions,
                IsActive = staff.IsActive,
                CreatedAt = staff.CreatedAt
            }).ToList();

            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            return Ok(new ResponseDTO<List<StaffDTO>>
            {
                IsSuccess = true,
                Result = staffDTOs,
                Message = "Successfully retrieved filtered & paginated staff list.",
                Pagination = new PaginationDTO
                {
                    Page = page,
                    Limit = limit,
                    TotalItems = totalItems,
                    TotalPages = totalPages
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve staff list with filters and pagination.");
            return StatusCode(500, new ResponseDTO<List<StaffDTO>>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving the staff list.",
                Result = null
            });
        }
    }


    [HttpGet("{staffId}")]
    public async Task<ActionResult> GetAdminById(long staffId)
    {
        try
        {
            var staff = await _adminService.GetStaffByIdService(staffId);

            if (staff == null)
            {
                _logger.LogWarning("Staff with ID {StaffId} not found.", staffId);
                return NotFound(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Staff not found!",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Fetched staff with ID: {StaffId}", staffId);

            return Ok(new ResponseDTO<StaffDTO>
            {
                Result = new StaffDTO
                {
                    AdminId = staff.AdminId,
                    FullName = staff.FullName,
                    PhoneNumber = staff.PhoneNumber,
                    Email = staff.Email,
                    Username = staff.Username,
                    Password = staff.Password,
                    DateOfBirth = staff.DateOfBirth,
                    Gender = staff.Gender,
                    Location = staff.Location,
                    ProfilePicture = staff.ProfilePicture,
                    Role = staff.Role,
                    Permissions = staff.Permissions,
                    IsActive = staff.IsActive,
                    CreatedAt = staff.CreatedAt
                },
                Message = "Get staff by ID successfully!",
                IsSuccess = true
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error getting staff by ID: {StaffId}", staffId);
            return BadRequest(new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Error getting staff by ID!",
                IsSuccess = false
            });
        }
    }

    [HttpPut("update_staff")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateStaff([FromForm] StaffDTO staff)
    {
        if (staff == null)
        {
            _logger.LogWarning("UpdateStaff failed: staff object is null.");
            return BadRequest(new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Staff object is null",
                IsSuccess = false
            });
        }

        try
        {
            var staffToUpdate = await _adminService.GetStaffByIdService(staff.AdminId);
            if (staffToUpdate == null)
            {
                _logger.LogWarning("UpdateStaff failed: staff not found with ID = {StaffId}", staff.AdminId);
                return NotFound(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Staff not found",
                    IsSuccess = false
                });
            }

            // ✅ Check nếu Email đã được dùng bởi người khác
            if (await _adminService.CheckEmailExistsService(staff.Email, staff.AdminId))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Email already exists. Please use another.",
                    IsSuccess = false
                });

            // ✅ Check nếu Username đã được dùng bởi người khác
            if (await _adminService.CheckUsernameExistsService(staff.Username, staff.AdminId))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Username already exists. Please choose another.",
                    IsSuccess = false
                });

            // ✅ Check nếu SĐT đã được dùng bởi người khác
            if (await _adminService.CheckPhoneNumberExistsService(staff.PhoneNumber, staff.AdminId))
                return Conflict(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = "Phone number already exists. Please use another.",
                    IsSuccess = false
                });

            // ✅ Validate Role
            var allowedRoles = new[] { "Admin", "Staff_Content", "Staff_Event" };
            var role = string.IsNullOrEmpty(staff.Role) ? "Admin" : staff.Role.Trim();
            if (!allowedRoles.Contains(role))
            {
                _logger.LogWarning("Invalid role provided: {Role}", role);
                return BadRequest(new ResponseDTO<StaffDTO>
                {
                    Result = null,
                    Message = $"Invalid Role: {role}. Allowed values: {string.Join(", ", allowedRoles)}",
                    IsSuccess = false
                });
            }

            // ✅ Update thông tin
            staffToUpdate.FullName = staff.FullName;
            staffToUpdate.Username = staff.Username;
            staffToUpdate.Email = staff.Email;
            staffToUpdate.PhoneNumber = staff.PhoneNumber;
            staffToUpdate.DateOfBirth = staff.DateOfBirth;
            staffToUpdate.Gender = staff.Gender;
            staffToUpdate.Location = staff.Location;
            staffToUpdate.Role = role;
            staffToUpdate.Permissions = staff.Permissions;
            staffToUpdate.IsActive = staff.IsActive;
            staffToUpdate.UpdatedAt = DateTime.UtcNow;

            // ✅ Handle ảnh mới (nếu có)
            if (staff.File != null && staff.File.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var fileExtension = Path.GetExtension(staff.File.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                    return BadRequest(new ResponseDTO<StaffDTO>
                    {
                        Result = null,
                        Message = "Unsupported image format. Only .jpg, .jpeg, .png allowed.",
                        IsSuccess = false
                    });

                if (staff.File.Length > 5 * 1024 * 1024)
                    return BadRequest(new ResponseDTO<StaffDTO>
                    {
                        Result = null,
                        Message = "Image file exceeds 5MB limit.",
                        IsSuccess = false
                    });

                var imgUrl = await _fileService.UploadImageAsync(staff.File);
                staffToUpdate.ProfilePicture = imgUrl;
            }

            // ✅ Lưu thay đổi
            var updatedStaff = await _adminService.UpdateStaffService(staffToUpdate);

            _logger.LogInformation("Updated staff with ID: {StaffId}", staff.AdminId);

            return Ok(new ResponseDTO<StaffDTO>
            {
                Result = staff,
                Message = "Staff updated successfully!",
                IsSuccess = true
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Exception occurred while updating staff.");
            return StatusCode(500, new ResponseDTO<StaffDTO>
            {
                Result = null,
                Message = "Internal server error: " + e.Message,
                IsSuccess = false
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchAdmins(
        [FromQuery] DateTime? dateOfBirth,
        [FromQuery] string? gender,
        [FromQuery] string? location,
        [FromQuery] string? role,
        [FromQuery] bool? isActive,
        [FromQuery] string? keyword)
    {
        try
        {
            _logger.LogInformation(
                "🔍 Searching admins with filters: DOB={DateOfBirth}, Gender={Gender}, Location={Location}, Role={Role}, IsActive={IsActive}, Keyword={Keyword}",
                dateOfBirth?.ToString("yyyy-MM-dd"), gender, location, role, isActive, keyword);

            var admins = await _adminService.SearchAdminsAsync(
                dateOfBirth, gender, location, role, isActive, keyword);

            if (admins == null || admins.Count == 0)
            {
                _logger.LogWarning("⚠️ No matching admins found.");
                return Ok(new ResponseDTO<List<StaffDTO>>
                {
                    IsSuccess = true,
                    Message = "No matching admins found.",
                    Result = new List<StaffDTO>()
                });
            }

            // Map to DTO
            var staffDtos = admins.Select(admin => new StaffDTO
            {
                AdminId = (int)admin.AdminId,
                FullName = admin.FullName,
                Username = admin.Username,
                Email = admin.Email,
                PhoneNumber = admin.PhoneNumber ?? "",
                DateOfBirth = admin.DateOfBirth,
                Gender = admin.Gender ?? "",
                Location = admin.Location ?? "",
                Role = admin.Role,
                ProfilePicture = admin.ProfilePicture ?? "",
                IsActive = admin.IsActive,
                CreatedAt = admin.CreatedAt
            }).ToList();

            return Ok(new ResponseDTO<List<StaffDTO>>
            {
                IsSuccess = true,
                Message = "Admin search successful",
                Result = staffDtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error occurred while searching admins.");
            return StatusCode(500, new ResponseDTO<List<StaffDTO>>
            {
                IsSuccess = false,
                Message = "Internal server error while searching admins.",
                Result = new List<StaffDTO>()
            });
        }
    }
}