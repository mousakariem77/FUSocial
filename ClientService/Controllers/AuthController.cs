using System.Net.Http.Headers;
using System.Security.Claims;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using ClientService.Utils.ExceptionCustom;
using ClientService.Utils.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace ClientService.Controllers;

public class AuthController : BaseController
{
    private readonly ApiService _responseDto;

    public AuthController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _responseDto = apiService;
    }

    public IActionResult Login()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            ModelState.AddModelError(string.Empty, "Email is required.");
            return View();
        }

        try
        {
            var response = await _apiResponse.PostTAsyncNoHandle<string, string>("api/auth/recover_password", email);

            if (response.IsSuccess)
            {
                _logger.LogInformation("Password reset link sent to email: {Email}", email);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] =
                    "If the email exists in our system, a password reset link has been sent to your inbox.";
                return View();
            }

            _logger.LogWarning("Failed to send password reset link for email: {Email}. Response: {Message}", email,
                response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to process your request. Please try again later.";
            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing forgot password request for email: {Email}", email);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            return View();
        }
    }

    public IActionResult OTP()
    {
        return View();
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginDTO loginDto)
    {
        try
        {

            if (!ModelState.IsValid) return View(loginDto);

            var response = await _apiResponse.LoginAsync<LoginDTO, string>("api/auth/login", loginDto);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogWarning("Login failed for user: {Username}. Response: {Message}", loginDto.username,
                    response?.Message ?? "Unknown error");
                ModelState.AddModelError(string.Empty, response?.Message ?? "An unexpected error occurred.");
                return View(loginDto);
            }

            // ✅ SỬA: Set cookie expiration based on RememberMe
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Expires = loginDto.RememberMe
                    ? DateTime.Now.AddDays(1)
                    : DateTime.Now.AddHours(1), // 1 day if remember me, 1 hour if not
                SameSite = SameSiteMode.Lax
            };

            Response.Cookies.Append("AuthToken", response.Result, cookieOptions);
            HttpContext.Session.SetString("AuthToken", response.Result);

            var savedToken = Request.Cookies["AuthToken"];
            _logger.LogInformation(
                $"Token saved: {!string.IsNullOrEmpty(savedToken)}, RememberMe: {loginDto.RememberMe}");

            try
            {
                await ReloadFriends(forceReload: true);
                _logger.LogInformation("Friends list reloaded successfully for user: {Username}", loginDto.username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reload friends list for user: {Username}", loginDto.username);
            }

            return RedirectToAction("Index", "Home");
        }
        catch (AccountLockedException e)
        {
            _logger.LogWarning(e, "Account locked: {message}", e.Message);
            return RedirectToAction("Locked", "Error");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while logging in");
            ModelState.AddModelError(string.Empty, "An error occurred while logging in.");
            return View(loginDto);
        }
    }

    [HttpGet]
    public IActionResult GoogleLogin()
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action("GoogleCallback", "Auth"),
            Items = { { "scheme", GoogleDefaults.AuthenticationScheme } }
        };

        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    public async Task<IActionResult> GoogleCallback()
    {
        if (Request.Query.ContainsKey("error"))
        {
            var error = Request.Query["error"].ToString();
            TempData["error"] = error;
            _logger.LogWarning("Google authentication error: {Error}", error);
            return RedirectToAction("Login");
        }

        try
        {
            var authenticateResult = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

            if (!authenticateResult.Succeeded)
            {
                _logger.LogWarning("External authentication failed: {FailureMessage}",
                    authenticateResult.Failure?.Message);
                return RedirectToAction("Login");
            }

            var claims = authenticateResult.Principal.Identities.FirstOrDefault()
                ?.Claims.Select(claim => new
                {
                    claim.Issuer,
                    claim.OriginalIssuer,
                    claim.Type,
                    claim.Value
                });

            // Get user information from claims
            var email = authenticateResult.Principal.FindFirstValue(ClaimTypes.Email);
            var name = authenticateResult.Principal.FindFirstValue(ClaimTypes.Name);
            var givenName = authenticateResult.Principal.FindFirstValue(ClaimTypes.GivenName);
            var surname = authenticateResult.Principal.FindFirstValue(ClaimTypes.Surname);
            var nameIdentifier = authenticateResult.Principal.FindFirstValue(ClaimTypes.NameIdentifier);

            // Check if user already exists
            var loginResponse = await _apiResponse.LoginMail<string, string>("api/auth/login_email", email);

            if (loginResponse.IsSuccess)
            {
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    Expires = DateTime.Now.AddDays(1),
                    SameSite = SameSiteMode.Lax
                };

                if (loginResponse.Result != null)
                {
                    Response.Cookies.Append("AuthToken", loginResponse.Result, cookieOptions);
                    HttpContext.Session.SetString("AuthToken", loginResponse.Result);
                }

                var savedToken = Request.Cookies["AuthToken"];
                _logger.LogInformation($"Token saved: {!string.IsNullOrEmpty(savedToken)}, GoogleAuth: true");

                return RedirectToAction("Index", "Home");
            }

            // User doesn't exist, create RegisterDTO with Google info
            var registerDto = new RegisterDTO
            {
                Email = email,
                FullName = name,
                Username = email?.Split('@')[0]
            };

            // Save info to Session for use in Register
            HttpContext.Session.SetString("RegisterDTO", JsonConvert.SerializeObject(registerDto));
            HttpContext.Session.SetString("GoogleAuth", "true");

            return RedirectToAction("Register");
        }
        catch (AccountLockedException e)
        {
            _logger.LogWarning(e, "Account locked: {message}", e.Message);
            return RedirectToAction("Locked", "Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred during Google authentication");
            ModelState.AddModelError(string.Empty, "An error occurred while logging in.");
            return RedirectToAction("Login");
        }
    }

    private CookieOptions CreateAuthCookieOptions(bool rememberMe = false)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            Expires = rememberMe ? DateTime.Now.AddDays(1) : DateTime.Now.AddHours(1),
            SameSite = SameSiteMode.Lax
        };
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");

        var viewModel = new RegisterViewModel
        {
            CampusList = responseCampus.Result ?? new List<CampusDTO>(),
            IsGoogleAuth = HttpContext.Session.GetString("GoogleAuth") == "true"
        };

        if (HttpContext.Session.GetString("RegisterDTO") is string json)
            viewModel.RegisterDTO = JsonConvert.DeserializeObject<RegisterDTO>(json);
        else
            viewModel.RegisterDTO = new RegisterDTO();

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel register)
    {
        try
        {
            var isGoogleAuth = HttpContext.Session.GetString("GoogleAuth") == "true";

            if (register.RegisterDTO == null)
            {
                _logger.LogWarning("Invalid registration data provided.");
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid registration data.";
                ModelState.AddModelError(string.Empty, "Invalid registration data.");

                // Reload CampusList when error occurs
                var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                register.CampusList = responseCampus.Result ?? new List<CampusDTO>();
                register.IsGoogleAuth = isGoogleAuth;
                return View(register);
            }

            var isValidRegister = ValidationHelper.ValidateModel(register.RegisterDTO, ModelState);

            if (!isValidRegister)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please correct the validation errors.";

                var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                register.CampusList = responseCampus.Result ?? new List<CampusDTO>();
                register.IsGoogleAuth = isGoogleAuth;
                return View(register);
            }


            if (register.RegisterDTO.File == null || register.RegisterDTO.File.Length == 0)
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "avatar_main.jpg");

                if (System.IO.File.Exists(filePath))
                {
                    var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    register.RegisterDTO.File =
                        new FormFile(fileStream, 0, fileStream.Length, "file", "avatar_main.jpg")
                        {
                            Headers = new HeaderDictionary(),
                            ContentType = "image/jpg"
                        };
                }
                else
                {
                    _logger.LogError("Default avatar image not found at path: {FilePath}", filePath);
                    TempData["Error"] = "true";
                    TempData["ErrorMessage"] = "Default avatar image not found.";
                    ModelState.AddModelError(string.Empty, "Default avatar image not found.");

                    // Reload CampusList when file error occurs
                    var responseCampusFile = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                    register.CampusList = responseCampusFile.Result ?? new List<CampusDTO>();
                    register.IsGoogleAuth = isGoogleAuth;
                    return View(register);
                }
            }

            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(register.RegisterDTO.FullName ?? string.Empty), "FullName");
            formData.Add(new StringContent(register.RegisterDTO.Username ?? string.Empty), "Username");
            formData.Add(new StringContent(register.RegisterDTO.Email ?? string.Empty), "Email");
            formData.Add(new StringContent(register.RegisterDTO.Password ?? string.Empty), "Password");
            formData.Add(new StringContent(register.RegisterDTO.StudentId ?? string.Empty), "StudentId");
            formData.Add(new StringContent(register.RegisterDTO.IsAlumni.ToString().ToLower()), "IsAlumni");
            formData.Add(new StringContent(register.RegisterDTO.CampusId?.ToString() ?? string.Empty), "CampusId");

            var fileContent = new StreamContent(register.RegisterDTO.File.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(register.RegisterDTO.File.ContentType);
            formData.Add(fileContent, "File", register.RegisterDTO.File.FileName);

            var response = await _apiResponse.PostMultipartAsync<RegisterDTO>("api/auth/register", formData);

            if (response.IsSuccess)
            {
                HttpContext.Session.Remove("RegisterDTO");
                HttpContext.Session.Remove("GoogleAuth");
                var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                register.CampusList = responseCampus.Result ?? new List<CampusDTO>();
                TempData["Success"] = "true";
                return View(register);
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message;
            ModelState.AddModelError(string.Empty, response.Message ?? "Registration failed.");

            // Reload CampusList when registration fails
            var responseCampusRegister = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
            register.CampusList = responseCampusRegister.Result ?? new List<CampusDTO>();
            register.IsGoogleAuth = isGoogleAuth;
            return View(register);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while registering");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while registering.";
            var isGoogleAuth = HttpContext.Session.GetString("GoogleAuth") == "true";

            // Reload CampusList when exception occurs
            var responseCampusException = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
            register.CampusList = responseCampusException.Result ?? new List<CampusDTO>();
            register.IsGoogleAuth = isGoogleAuth;
            return View(register);
        }
    }

    public async Task<IActionResult> LogoutUser()
    {
        try
        {
            var userId = GetUserId();
            var response = await _apiResponse.PostAsync<string>($"api/auth/logout_user/{userId}");
            await _friendsCache.ClearFriends(userId);
            Response.Cookies.Delete("AuthToken", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/"
            });

            HttpContext.Session.Clear();
            _logger?.LogInformation("User logged out successfully");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during logout process");
        }

        return RedirectToAction("Login", "Auth");
    }

    public async Task<IActionResult> LogoutAdmin()
    {
        try
        {
            var adminId = GetUserId();
            var response = await _apiResponse.PostAsync<string>($"api/auth/logout_admin/{adminId}");
            Response.Cookies.Delete("AuthToken", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/"
            });

            HttpContext.Session.Clear();
            _logger?.LogInformation("User logged out successfully");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during logout process");
        }

        return RedirectToAction("Login", "Admin");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAccount()
    {
        try
        {
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "User is not authenticated.";
                return RedirectToAction("Login");
            }

            var dto = new UpdateIsDeletedDTO
            {
                UserId = userId,
                IsDeleted = true
            };

            var response =
                await _apiResponse.PutTAsync<UpdateIsDeletedDTO, UpdateIsDeletedDTO>("api/user/soft-delete", dto);

            if (response.IsSuccess) return await LogoutUser();

            TempData["Error"] = response.Message ?? "Failed to delete account.";
            return RedirectToAction("EditUser", "User");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while deleting account.");
            TempData["Error"] = "Unexpected error occurred.";
            return RedirectToAction("EditUser", "User");
        }
    }
}