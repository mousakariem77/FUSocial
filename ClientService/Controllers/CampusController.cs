using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class CampusController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<CampusController> _logger;
    private readonly TokenHelper _tokenHelper;

    public CampusController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<CampusController> logger)
    {
        _apiResponse = apiResponse;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    private int? GetUserId()
    {
        var token = Request.Cookies["AuthToken"];
        if (string.IsNullOrEmpty(token)) return null;

        try
        {
            return _tokenHelper.GetIdFromToken(token);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting user ID from token.");
            return null;
        }
    }

    public async Task<IActionResult> Index(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "CampusManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>(
                $"api/Campus/pagination?page={page}&limit={limit}");

            if (responseCampus == null || !responseCampus.IsSuccess || responseCampus.Result == null)
            {
                _logger.LogError("Failed to fetch campuses: {Message}", responseCampus?.Message ?? "Unknown error.");
                return View(new CampusViewIndexDTO { UserId = userId.Value });
            }

            var pagination = responseCampus.Pagination;

            return View(new CampusViewIndexDTO
            {
                UserId = userId.Value,
                ListCampuses = responseCampus.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching campuses: {Message}", e.Message);
            return View(new CampusViewIndexDTO());
        }
    }

    private async Task PopulateCampusListForViewModel(CampusViewIndexDTO model, int page = 1, int limit = 5)
    {
        var userId = GetUserId();
        model.UserId = userId ?? 0;

        var response = await _apiResponse.GetTAsync<List<CampusDTO>>(
            $"api/Campus/pagination?page={page}&limit={limit}");

        if (response != null && response.IsSuccess && response.Result != null)
        {
            model.ListCampuses = response.Result;
            model.Pagination = response.Pagination;
        }
        else
        {
            model.ListCampuses = new List<CampusDTO>();
            model.Pagination = new PaginationDTO(); // hoặc null
        }
    }


    [HttpPost]
    public async Task<IActionResult> Create(CampusViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "CampusManagement";
            var campusDTO = model.CampusDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách campus và phân trang
                await PopulateCampusListForViewModel(model);

                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateCampusListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            campusDTO.CreatedBy = userId;


            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(campusDTO.CampusName ?? ""), "CampusName");
            formData.Add(new StringContent(campusDTO.Address ?? ""), "Address");

            var response = await _apiResponse.PostTAsync<CampusDTO, object>("api/campus", campusDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Campus was created successfully!";
                return RedirectToAction("Index", "Campus");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to create campus.";

            // 🔁 Load lại dữ liệu nếu tạo thất bại
            await PopulateCampusListForViewModel(model);

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while creating campus.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            // 🔁 Vẫn load lại dữ liệu để tránh trang trống
            await PopulateCampusListForViewModel(model);

            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Edit(CampusViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "CampusManagement";
            var campusDTO = model.CampusDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách campuses
                await PopulateCampusListForViewModel(model);
                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateCampusListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            campusDTO.CreatedBy = userId;
            campusDTO.IsDeleted = false;

            var response = await _apiResponse.PutTAsync<CampusDTO, object>("api/Campus", campusDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Campus updated successfully!";
                return RedirectToAction("Index", "Campus");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update campus.";

            await PopulateCampusListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while updating campus.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateCampusListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Delete(CampusViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "CampusManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateCampusListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            model.CampusDTO.DeletedBy = userId;

            var campusId = model.CampusDTO?.CampusId ?? 0;
            var endpoint = $"api/Campus?campusId={campusId}&userId={userId}";
            var result = await _apiResponse.DeleteAsync<string>(endpoint);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Campus deleted successfully!";
                return RedirectToAction("Index", "Campus");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "Failed to delete campus.";

            await PopulateCampusListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while deleting campus.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateCampusListForViewModel(model);
            return View("Index", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchCampuses(string? keyword, bool? isDeleted)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            isDeleted ??= false;

            var query = $"api/Campus/Search?keyword={keyword}&isDeleted={isDeleted}";

            var response = await _apiResponse.GetTAsync<List<CampusDTO>>(query);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search campuses: {Message}", response?.Message ?? "Unknown error.");
                var emptyModel = new CampusViewIndexDTO
                {
                    UserId = userId.Value,
                    ListCampuses = new List<CampusDTO>(),
                    Pagination = new PaginationDTO()
                };
                return View("Index", emptyModel);
            }

            var model = new CampusViewIndexDTO
            {
                UserId = userId.Value,
                ListCampuses = response.Result,
                Pagination = response.Pagination
            };

            ViewBag.Keyword = keyword;
            ViewBag.IsDeleted = isDeleted;

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm hoặc lọc cơ sở.");

            var userId = GetUserId();
            var errorModel = new CampusViewIndexDTO
            {
                UserId = userId ?? 0,
                ListCampuses = new List<CampusDTO>(),
                Pagination = new PaginationDTO()
            };

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tìm kiếm cơ sở.";

            return View("Index", errorModel);
        }
    }
}