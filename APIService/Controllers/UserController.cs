using APIService.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : Controller
{
    private readonly IAuthService _authService;
    private readonly FileService _fileService;
    private readonly ILogger<UserController> _logger;
    private readonly IUserService _userService;

    public UserController(IUserService userService, IAuthService authService, FileService fileService,
        ILogger<UserController> logger)
    {
        _userService = userService;
        _authService = authService;
        _fileService = fileService;
        _logger = logger;
    }


    [HttpGet]
    [Authorize(Policy = "AllUsers")]
    public async Task<IActionResult> GetAllUser()
    {
        try
        {
            var users = await _userService.GetUsersService();
            var userDTOs = new List<UserDTO>();

            foreach (var user in users)
                userDTOs.Add(new UserDTO
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber,
                    Email = user.Email,
                    Username = user.Username,
                    Password = user.Password,
                    DateOfBirth = user.DateOfBirth,
                    Gender = user.Gender,
                    IsAlumni = user.IsAlumni,
                    ProfilePicture = user.ProfilePicture,
                    CoverPicture = user.CoverPicture,
                    LoginAt = user.LoginAt,
                    LogoutAt = user.LogoutAt,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt,
                    IsDeleted = user.IsDeleted
                });

            return Ok(new ResponseDTO<List<UserDTO>>
            {
                Result = userDTOs,
                Message = "Get all users successfully!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all users");
            return BadRequest(new ResponseDTO<List<UserDTO>>
            {
                Result = new List<UserDTO>(),
                Message = "Error getting all users!",
                IsSuccess = false
            });
        }
    }


    [HttpGet("birthday/{userId}")]
    [Authorize(Policy = "UserOnly")]
    public async Task<IActionResult> GetFriendsBirthdayToday(long userId)
    {
        try
        {
            if (userId <= 0)
                return BadRequest(new ResponseDTO<List<UserDTO>>
                {
                    Result = null,
                    Message = "Invalid User ID!",
                    IsSuccess = false
                });

            var friends = await _userService.GetFriendsBirthdayTodayService(userId);

            if (friends == null || !friends.Any())
                return Ok(new ResponseDTO<List<UserDTO>>
                {
                    Result = new List<UserDTO>(),
                    Message = "No friends with birthday today found!",
                    IsSuccess = true
                });

            var friendDTOs = friends.Select(friend => new UserDTO
            {
                UserId = friend.UserId,
                FullName = friend.FullName,
                Username = friend.Username,
                Email = friend.Email,
                PhoneNumber = friend.PhoneNumber,
                DateOfBirth = friend.DateOfBirth,
                Gender = friend.Gender,
                IsAlumni = friend.IsAlumni,
                ProfilePicture = friend.ProfilePicture,
                CoverPicture = friend.CoverPicture,
                LoginAt = friend.LoginAt,
                LogoutAt = friend.LogoutAt,
                CreatedAt = friend.CreatedAt,
                UpdatedAt = friend.UpdatedAt,
                IsDeleted = friend.IsDeleted,
                CampusId = friend.CampusId
            }).ToList();

            return Ok(new ResponseDTO<List<UserDTO>>
            {
                Result = friendDTOs,
                Message = $"Found {friendDTOs.Count} friends with birthday today!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting friends with birthday today for user: {UserId}", userId);
            return StatusCode(500, new ResponseDTO<List<UserDTO>>
            {
                Result = null,
                Message = "An error occurred while getting friends with birthday today!",
                IsSuccess = false
            });
        }
    }

    [HttpGet]
    [Route("profile/{id}")]
    [Authorize(Policy = "AllUsers")]
    public async Task<IActionResult> Profile(long? id)
    {
        try
        {
            if (id == null)
                return BadRequest(new ResponseDTO<UserDTO>
                {
                    Result = null,
                    Message = "User id is null!",
                    IsSuccess = false
                });

            var user = await _userService.GetUserByIdService(id.Value);

            if (user == null)
                return NotFound(new ResponseDTO<UserDTO>
                {
                    Result = null,
                    Message = "User not found!",
                    IsSuccess = false
                });

            var userDTO = new UserDTO
            {
                UserId = user.UserId,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email,
                StudentId = user.StudentId,
                Username = user.Username,
                Password = user.Password,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                IsAlumni = user.IsAlumni,
                ProfilePicture = user.ProfilePicture,
                CoverPicture = user.CoverPicture,
                LoginAt = user.LoginAt,
                LogoutAt = user.LogoutAt,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                IsDeleted = user.IsDeleted,
                CampusId = user.CampusId
            };

            return Ok(new ResponseDTO<UserDTO>
            {
                Result = userDTO,
                Message = "Get user successfully!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user profile for id: {UserId}", id);
            return BadRequest(new ResponseDTO<UserDTO>
            {
                Result = null,
                Message = "Error getting user!",
                IsSuccess = false
            });
        }
    }

    [HttpGet("pagination")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllUsersPagination(
        [FromQuery] string? keyword = null,
        [FromQuery] bool? isDeleted = null,
        [FromQuery] string? gender = null,
        [FromQuery] DateOnly? dob = null,
        [FromQuery] long? campusId = null,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10)
    {
        try
        {
            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            // Gọi service có hỗ trợ filter + phân trang
            var users = await _userService.GetUsersWithPaginationAsync(
                keyword, isDeleted, gender, dob, offset, limit, campusId);

            var userDTOs = users.Items.Select(user => new UserDTO
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                IsAlumni = user.IsAlumni,
                ProfilePicture = user.ProfilePicture,
                CoverPicture = user.CoverPicture,
                LoginAt = user.LoginAt,
                LogoutAt = user.LogoutAt,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                IsDeleted = user.IsDeleted,
                CampusId = user.CampusId
            }).ToList();

            var totalPages = (int)Math.Ceiling((double)users.TotalCount / limit);

            return Ok(new ResponseDTO<List<UserDTO>>
            {
                IsSuccess = true,
                Result = userDTOs,
                Message = "Successfully retrieved filtered & paginated users.",
                Pagination = new PaginationDTO
                {
                    Page = page,
                    Limit = limit,
                    TotalItems = users.TotalCount,
                    TotalPages = totalPages
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving filtered user list with pagination");
            return StatusCode(500, new ResponseDTO<List<UserDTO>>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving user list.",
                Result = null
            });
        }
    }


    [HttpGet("GetUsersRandom")]
    public async Task<IActionResult> GetListRandomUsers(int count)
    {
        try
        {
            var users = await _userService.GetListUserRandom(count);
            var userDTOs = new List<UserDTO>();

            foreach (var user in users)
                userDTOs.Add(new UserDTO
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber,
                    Email = user.Email,
                    Username = user.Username,
                    Password = user.Password,
                    DateOfBirth = user.DateOfBirth,
                    Gender = user.Gender,
                    IsAlumni = user.IsAlumni,
                    ProfilePicture = user.ProfilePicture,
                    CoverPicture = user.CoverPicture,
                    LoginAt = user.LoginAt,
                    LogoutAt = user.LogoutAt,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt,
                    IsDeleted = user.IsDeleted
                });

            return Ok(new ResponseDTO<List<UserDTO>>
            {
                Result = userDTOs,
                Message = "Get random users successfully!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting random users");
            return BadRequest(new ResponseDTO<List<UserDTO>>
            {
                Result = new List<UserDTO>(),
                Message = "Error getting random users!",
                IsSuccess = false
            });
        }
    }

    [HttpPut("delete_status")]
    public async Task<IActionResult> UpdateIsDeleted([FromQuery] long userId, [FromQuery] bool isDeleted)
    {
        try
        {
            if (userId <= 0)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Invalid User ID.",
                    Result = null
                });

            var user = await _userService.GetUserByIdService(userId);
            if (user == null)
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = $"User with ID {userId} not found.",
                    Result = null
                });

            user.IsDeleted = isDeleted;
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userService.UpdateUserService(user);
            if (result == null)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Failed to update user status.",
                    Result = null
                });

            _logger.LogInformation("User ID {UserId} status updated: IsDeleted = {IsDeleted}", userId, isDeleted);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = $"User ID {userId} has been updated. IsDeleted = {isDeleted}",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating IsDeleted for user ID {UserId}", userId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An unexpected error occurred.",
                Result = null
            });
        }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UserDTO user)
    {
        try
        {
            if (user == null)
                return BadRequest(new ResponseDTO<UserDTO>
                {
                    Result = null,
                    Message = "Invalid client request!",
                    IsSuccess = false
                });

            var updateToUser = await _userService.GetUserByIdService(user.UserId);

            if (updateToUser == null)
                return NotFound(new ResponseDTO<UserDTO>
                {
                    Result = null,
                    Message = "User not found!",
                    IsSuccess = false
                });

            // Update only the fields that should be updated
            updateToUser.FullName = user.FullName;
            updateToUser.PhoneNumber = user.PhoneNumber;
            updateToUser.Email = user.Email;
            updateToUser.DateOfBirth = user.DateOfBirth;
            updateToUser.Gender = user.Gender;
            updateToUser.IsAlumni = user.IsAlumni;
            updateToUser.CampusId = user.CampusId;
            updateToUser.UpdatedAt = DateTime.UtcNow;

            var userUpdate = await _userService.UpdateUserService(updateToUser);

            if (userUpdate == null)
                return BadRequest(new ResponseDTO<UserDTO>
                {
                    Result = null,
                    Message = "Error updating user!",
                    IsSuccess = false
                });

            _logger.LogInformation("User profile updated successfully for id: {UserId}", user.UserId);

            // Return updated user
            var updatedUserDTO = new UserDTO
            {
                UserId = updateToUser.UserId,
                FullName = updateToUser.FullName,
                PhoneNumber = updateToUser.PhoneNumber,
                Email = updateToUser.Email,
                Username = updateToUser.Username,
                DateOfBirth = updateToUser.DateOfBirth,
                Gender = updateToUser.Gender,
                IsAlumni = updateToUser.IsAlumni,
                ProfilePicture = updateToUser.ProfilePicture,
                CoverPicture = updateToUser.CoverPicture,
                UpdatedAt = updateToUser.UpdatedAt,
                IsDeleted = updateToUser.IsDeleted,
                CampusId = updateToUser.CampusId,
                StudentId = updateToUser.StudentId
            };

            return Ok(new ResponseDTO<UserDTO>
            {
                Result = updatedUserDTO,
                Message = "Update user successfully!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user profile for id: {UserId}", user?.UserId);
            return BadRequest(new ResponseDTO<UserDTO>
            {
                Result = null,
                Message = "Error updating user!",
                IsSuccess = false
            });
        }
    }

    [HttpPut("profile_img")]
    [Consumes("multipart/form-data")]
    [Authorize(Policy = "UserOnly")]
    public async Task<IActionResult> UpdateProfileImg([FromForm] UploadImgDTO uploadImgDTO)
    {
        return await UpdateUserImage(uploadImgDTO.userId, uploadImgDTO.File, true);
    }

    [HttpPut("cover_img")]
    [Consumes("multipart/form-data")]
    [Authorize(Policy = "UserOnly")]
    public async Task<IActionResult> UpdateCoverImg([FromForm] UploadImgDTO uploadImgDTO)
    {
        return await UpdateUserImage(uploadImgDTO.userId, uploadImgDTO.File, false);
    }

    private async Task<IActionResult> UpdateUserImage(long userId, IFormFile file, bool isProfileImage)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "No file uploaded.",
                    Result = null
                });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(fileExtension))
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Unsupported file format. Only .jpg, .jpeg, .png are allowed.",
                    Result = null
                });

            if (file.Length > 5 * 1024 * 1024) // 5MB
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "File size exceeds the 5MB limit.",
                    Result = null
                });

            var imgUrl = await _fileService.UploadImageAsync(file);

            var userUpdate = isProfileImage
                ? await _userService.UpdateUserProfilePictureService(userId, imgUrl)
                : await _userService.UpdateUserCoverPictureService(userId, imgUrl);

            if (userUpdate == null)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Failed to update user image.",
                    Result = null
                });

            _logger.LogInformation("User {ImageType} updated successfully for user id: {UserId}",
                isProfileImage ? "profile picture" : "cover picture", userId);

            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = "Update successful.",
                Result = new { imageUrl = imgUrl }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user image for userId: {UserId}", userId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An internal server error occurred.",
                Result = null
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? keyword = null,
        [FromQuery] bool? isDeleted = false,
        [FromQuery] string? gender = null,
        [FromQuery] DateOnly? dob = null)
    {
        try
        {
            var users = await _userService.SearchUsersService(keyword, isDeleted, gender, dob);

            var userDTOs = users.Select(user => new UserDTO
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                IsAlumni = user.IsAlumni,
                ProfilePicture = user.ProfilePicture,
                CoverPicture = user.CoverPicture,
                LoginAt = user.LoginAt,
                LogoutAt = user.LogoutAt,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                IsDeleted = user.IsDeleted
            }).ToList();

            return Ok(new ResponseDTO<List<UserDTO>>
            {
                IsSuccess = true,
                Message = "Search completed successfully.",
                Result = userDTOs
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user search");
            return StatusCode(500, new ResponseDTO<List<UserDTO>>
            {
                IsSuccess = false,
                Message = "An error occurred during the search.",
                Result = null
            });
        }
    }

    [HttpPut("soft-delete")]
    public async Task<IActionResult> SoftDeleteUser([FromBody] UpdateIsDeletedDTO dto)
    {
        try
        {
            if (dto.UserId <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", dto.UserId);
                return BadRequest(new ResponseDTO<UpdateIsDeletedDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            // Gọi hàm soft delete từ AuthService
            await _authService.SoftDeleteUserAsync((int)dto.UserId);

            _logger.LogInformation("Soft-deleted user ID: {UserId}", dto.UserId);

            return Ok(new ResponseDTO<UpdateIsDeletedDTO>
            {
                IsSuccess = true,
                Message = $"User ID {dto.UserId} soft-deleted successfully.",
                Result = dto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while soft deleting user ID {UserId}", dto.UserId);
            return StatusCode(500, new ResponseDTO<UpdateIsDeletedDTO>
            {
                IsSuccess = false,
                Message = "An unexpected error occurred.",
                Result = null
            });
        }
    }
}