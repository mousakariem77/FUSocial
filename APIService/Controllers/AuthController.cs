using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Repository.IRepository;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : Controller
{
    private readonly IAdminService _adminService;
    private readonly IAuthService _authService;
    private readonly FileService _fileService;
    private readonly ILogger<AuthController> _logger;
    private readonly TokenService _tokenService;
    private readonly IUserRepository _userRepository;

    public AuthController(IAuthService authService, TokenService tokenService,
        ILogger<AuthController> logger, FileService fileService, IUserRepository userRepository,
        IAdminService adminService)
    {
        _tokenService = tokenService;
        _authService = authService;
        _logger = logger;
        _fileService = fileService;
        _userRepository = userRepository;
        _adminService = adminService;
    }

    [HttpGet("check_userId")]
    public async Task<ActionResult> GetCurrentUserId()
    {
        var token = Request.Cookies["AuthToken"];

        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("Token not found in cookies.");
            return Unauthorized("Authentication token not found");
        }

        var currentUserId = _tokenService.GetIdFromToken(token);

        if (currentUserId == null)
        {
            _logger.LogWarning("Invalid or expired token.");
            return Unauthorized("Invalid or expired token");
        }

        _logger.LogInformation("Token valid. User ID: {UserId}", currentUserId);
        return Ok("Cookie: " + currentUserId + " Header: " + GetTokenFromHeader());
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

    [HttpPost("login")]
    public async Task<ActionResult> Login([FromBody] LoginDTO login)
    {
        if (login == null)
        {
            _logger.LogWarning("Login failed: Missing login data.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "Invalid client request!",
                IsSuccess = false
            });
        }


        var user = await _authService.UserLogin(login.username, login.password);

        if (user == null)
        {
            _logger.LogWarning("Login failed for username: {Username}", login.username);
            return Unauthorized(new ResponseDTO<string>
            {
                Result = "",
                Message = "Incorrect username or password!",
                IsSuccess = false
            });
        }

        if (user.IsDeleted == true)
        {
            _logger.LogWarning("Login failed for deleted user: {Username}", login.username);
            return StatusCode(423, new ResponseDTO<string>
            {
                Result = "",
                Message = "Your account has been deactivated. Please contact support for assistance.",
                IsSuccess = false
            });
        }


        var token = await _tokenService.CreateUserTokenAsync(user);
        _logger.LogInformation("User login successful for username: {Username}", login.username);

        return Ok(new ResponseDTO<string>
        {
            Result = token,
            Message = "Login successful!",
            IsSuccess = true
        });
    }

    [HttpPost("logout_user/{userId}")]
    public async Task<ActionResult> LogoutUser(long userId)
    {
        try
        {
            await _authService.UserLogout(userId);
            _logger.LogInformation("User with ID {UserId} logged out successfully.", userId);
            return Ok(new ResponseDTO<string>
            {
                Result = userId.ToString(),
                Message = "User logged out successfully!",
                IsSuccess = true
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred during user logout.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "An error occurred during logout!",
                IsSuccess = false
            });
        }
    }

    [HttpPost("logout_admin/{adminId}")]
    public async Task<ActionResult> LogoutAdmin(long adminId)
    {
        try
        {
            await _authService.AdminLogout(adminId);
            _logger.LogInformation("User with ID {UserId} logged out successfully.", adminId);
            return Ok(new ResponseDTO<string>
            {
                Result = adminId.ToString(),
                Message = "Admin logged out successfully!",
                IsSuccess = true
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred during Admin logout.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "An error occurred during logout!",
                IsSuccess = false
            });
        }
    }

    [HttpPost("login_email")]
    public async Task<ActionResult> Login([FromBody] string email)
    {
        try
        {
            if (email == null)
            {
                _logger.LogWarning("Login failed: Missing login data.");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Invalid client request!",
                    IsSuccess = false
                });
            }

            var user = await _authService.GetUserByEmailService(email);

            await _userRepository.LoginTimeUpdateAsync(user.UserId);
            if (user == null)
            {
                _logger.LogWarning("Login failed for Email: {Email}", email);
                return Unauthorized(new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Incorrect username or password!",
                    IsSuccess = false
                });
            }

            if (user.IsDeleted == true)
            {
                _logger.LogWarning("Login failed for deleted user: {Username}", user.Username);
                return StatusCode(423, new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Your account has been deactivated. Please contact support for assistance.",
                    IsSuccess = false
                });
            }

            var token = await _tokenService.CreateUserTokenAsync(user);
            _logger.LogInformation("User login successful for Email: {Email}", email);

            return Ok(new ResponseDTO<string>
            {
                Result = token,
                Message = "Login successful!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during user login.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "An error occurred during login!",
                IsSuccess = false
            });
        }
    }

    [HttpPost("admin_login")]
    public async Task<ActionResult> AdminLogin([FromBody] LoginDTO login)
    {
        try
        {
            if (login == null)
            {
                _logger.LogWarning("Admin login failed: Missing login data.");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Invalid client request!",
                    IsSuccess = false
                });
            }

            var admin = await _authService.AdminLogin(login.username, login.password);

            if (admin == null)
            {
                _logger.LogWarning("Admin login failed for username: {Username}", login.username);
                return Unauthorized(new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Incorrect username or password!",
                    IsSuccess = false
                });
            }

            if (!admin.IsActive)
            {
                _logger.LogWarning("Login failed for deleted user: {Username}", login.username);
                return StatusCode(423, new ResponseDTO<string>
                {
                    Result = "",
                    Message = "Your account has been deactivated. Please contact support for assistance.",
                    IsSuccess = false
                });
            }

            var token = await _tokenService.CreateAdminTokenAsync(admin);
            _logger.LogInformation("Admin login successful for username: {Username}", login.username);

            return Ok(new ResponseDTO<string>
            {
                Result = token,
                Message = "Login successful!",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during admin login.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "An error occurred during login!",
                IsSuccess = false
            });
        }
    }

    [HttpPost("register")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult> Register([FromForm] RegisterDTO register)
    {
        if (register == null)
        {
            _logger.LogWarning("Registration failed: Missing registration data.");
            return BadRequest(new ResponseDTO<RegisterDTO>
            {
                Result = null,
                Message = "Invalid client request!",
                IsSuccess = false
            });
        }

        var img = await _fileService.UploadImageAsync(register.File);

        var newUser = new User
        {
            FullName = register.FullName,
            Username = register.Username,
            Password = register.Password,
            Email = register.Email,
            StudentId = register.StudentId,
            ProfilePicture = img,
            CreatedAt = DateTime.UtcNow,
            IsAlumni = register.IsAlumni,
            CampusId = register.CampusId
        };

        var user = await _authService.Register(newUser);
        _logger.LogInformation("User registration successful: {Username}", newUser.Username);

        return Ok(new ResponseDTO<RegisterDTO>
        {
            Result = null,
            Message = "Registration successful!",
            IsSuccess = true
        });
    }


    [HttpPut("change_password")]
    public async Task<ActionResult> ChangePassword([FromBody] string newPass)
    {
        var userId = GetTokenFromHeader();

        if (userId == null)
        {
            _logger.LogWarning("Password change failed: Unauthorized.");
            return Unauthorized("Unauthorized.");
        }

        await _authService.UpdatePassword(userId.Value, newPass);
        _logger.LogInformation("Password changed for user ID: {UserId}", userId);

        return Ok(new ResponseDTO<string>
        {
            Result = newPass,
            Message = "Password changed successfully!",
            IsSuccess = true
        });
    }

    [HttpPost("recover_password")]
    public async Task<ActionResult> RecoverPassword([FromBody] string email)
    {
        await _authService.RecoverPasswordService(email);
        _logger.LogInformation("Password recovery email sent to: {Email}", email);

        return Ok(new ResponseDTO<string>
        {
            Result = email,
            Message = "Password recovery email sent successfully!",
            IsSuccess = true
        });
    }

    [HttpPost("recover_password_admin")]
    public async Task<ActionResult> RecoverPasswordAdmin([FromBody] string email)
    {
        await _authService.RecoverPasswordAdminService(email);
        _logger.LogInformation("Password recovery email sent to: {Email}", email);

        return Ok(new ResponseDTO<string>
        {
            Result = email,
            Message = "Password recovery email sent successfully!",
            IsSuccess = true
        });
    }

    [HttpPost("reset_password/{adminId}")]
    public async Task<ActionResult> ResetPasswordAdmin(long adminId)
    {
        var admin = await _adminService.GetStaffByIdService(adminId);
        if (admin == null)
        {
            _logger.LogWarning("Admin with ID {AdminId} not found for password reset.", adminId);
            return NotFound(new ResponseDTO<string>
            {
                Result = "",
                Message = "Admin not found!",
                IsSuccess = false
            });
        }

        await _authService.RecoverPasswordAdminService(admin.Email);
        _logger.LogInformation("Password recovery email sent to: {Email}", admin.Email);

        return Ok(new ResponseDTO<string>
        {
            Result = "",
            Message = "Password recovery email sent successfully!",
            IsSuccess = true
        });
    }

    [HttpDelete("delete_user")]
    public async Task<ActionResult> SoftDeleteUser()
    {
        var userId = GetTokenFromHeader();

        if (userId == null)
        {
            _logger.LogWarning("Soft delete failed: Unauthorized.");
            return Unauthorized("Unauthorized.");
        }

        try
        {
            await _authService.SoftDeleteUserAsync(userId.Value);
            _logger.LogInformation("Soft deleted user ID: {UserId}", userId);

            return Ok(new ResponseDTO<string>
            {
                Result = userId.ToString(),
                Message = "User account has been deactivated (soft deleted).",
                IsSuccess = true
            });
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, "User with ID {UserId} not found for soft delete.", userId);
            return NotFound(new ResponseDTO<string>
            {
                Result = "",
                Message = "User not found!",
                IsSuccess = false
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred during soft delete for user ID {UserId}.", userId);
            return BadRequest(new ResponseDTO<string>
            {
                Result = "",
                Message = "Error occurred while deleting user!",
                IsSuccess = false
            });
        }
    }
}