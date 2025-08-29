using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class MajorController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<MajorController> _logger;
    private readonly TokenHelper _tokenHelper;

    public MajorController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<MajorController> logger)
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
            ViewBag.ActivePage = "MajorManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Gọi API phân trang với page và limit
            var responseMajor = await _apiResponse.GetTAsync<List<MajorDTO>>(
                $"api/Major/pagination?page={page}&limit={limit}");

            if (responseMajor == null || !responseMajor.IsSuccess || responseMajor.Result == null)
            {
                _logger.LogError("Failed to fetch majors: {Message}", responseMajor?.Message ?? "Unknown error.");
                return View(new MajorViewIndexDTO { UserId = userId.Value });
            }

            var pagination = responseMajor.Pagination;

            return View(new MajorViewIndexDTO
            {
                UserId = userId.Value,
                ListMajors = responseMajor.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching majors: {Message}", e.Message);
            return View(new MajorViewIndexDTO());
        }
    }

    private async Task PopulateMajorListForViewModel(MajorViewIndexDTO model, int page = 1, int limit = 5)
    {
        var userId = GetUserId();
        model.UserId = userId ?? 0;

        var response = await _apiResponse.GetTAsync<List<MajorDTO>>(
            $"api/Major/pagination?page={page}&limit={limit}");

        if (response != null && response.IsSuccess && response.Result != null)
        {
            model.ListMajors = response.Result;
            model.Pagination = response.Pagination;
        }
        else
        {
            model.ListMajors = new List<MajorDTO>();
            model.Pagination = new PaginationDTO(); // hoặc null
        }
    }


    [HttpPost]
    public async Task<IActionResult> Create(MajorViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "MajorManagement";
            var majorDTO = model.MajorDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách major và phân trang
                await PopulateMajorListForViewModel(model);

                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateMajorListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            majorDTO.CreatedBy = userId;

            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(majorDTO.MajorName ?? ""), "MajorName");
            formData.Add(new StringContent(majorDTO.Description ?? ""), "Description");

            var response = await _apiResponse.PostTAsync<MajorDTO, object>("api/major", majorDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Major was created successfully!";
                return RedirectToAction("Index", "Major");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to create major.";

            // 🔁 Load lại dữ liệu nếu tạo thất bại
            await PopulateMajorListForViewModel(model);

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while creating major.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            // 🔁 Vẫn load lại dữ liệu để tránh trang trống
            await PopulateMajorListForViewModel(model);

            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Edit(MajorViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "MajorManagement";
            var majorDTO = model.MajorDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách majors
                await PopulateMajorListForViewModel(model);
                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateMajorListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            majorDTO.UpdatedBy = userId;
            majorDTO.IsDeleted = false;


            var response = await _apiResponse.PutTAsync<MajorDTO, object>("api/Major", majorDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Major updated successfully!";
                return RedirectToAction("Index", "Major");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update major.";

            await PopulateMajorListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while updating major.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateMajorListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Delete(MajorViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "MajorManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateMajorListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            model.MajorDTO.DeletedBy = userId;


            var majorId = model.MajorDTO?.MajorId ?? 0;
            var endpoint = $"api/Major?majorId={majorId}&userId={userId}";
            var result = await _apiResponse.DeleteAsync<string>(endpoint);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Major deleted successfully!";
                return RedirectToAction("Index", "Major");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "Failed to delete major.";

            // 🔁 Load lại danh sách majors nếu xóa thất bại
            await PopulateMajorListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while deleting major.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateMajorListForViewModel(model);
            return View("Index", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchMajors(string? keyword, bool? isDeleted)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Nếu người dùng không chọn trạng thái nào, mặc định là false
            isDeleted ??= false;

            var query = $"api/major/search?keyword={keyword}&isDeleted={isDeleted ?? false}";

            // Fix: Deserialize as List<MajorDTO> instead of ApiResponse<MajorViewIndexDTO>
            var response = await _apiResponse.GetTAsync<List<MajorDTO>>(query);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search majors: {Message}", response?.Message ?? "Unknown error.");
                // Return empty model instead of error view
                var emptyModel = new MajorViewIndexDTO
                {
                    UserId = userId.Value,
                    ListMajors = new List<MajorDTO>(),
                    Pagination = new PaginationDTO()
                };
                return View("Index", emptyModel);
            }

            // Create the view model with search results
            var model = new MajorViewIndexDTO
            {
                UserId = userId.Value,
                ListMajors = response.Result,
                Pagination = response.Pagination // This will be null for search results
            };

            // Store search parameters for the view
            ViewBag.Keyword = keyword;
            ViewBag.IsDeleted = isDeleted;

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm hoặc lọc danh sách ngành.");

            // Return empty model instead of error view
            var userId = GetUserId();
            var errorModel = new MajorViewIndexDTO
            {
                UserId = userId ?? 0,
                ListMajors = new List<MajorDTO>(),
                Pagination = new PaginationDTO()
            };

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tìm kiếm ngành học.";

            return View("Index", errorModel);
        }
    }
}