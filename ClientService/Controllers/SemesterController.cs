using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class SemesterController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<SemesterController> _logger;
    private readonly TokenHelper _tokenHelper;

    public SemesterController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<SemesterController> logger)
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
            ViewBag.ActivePage = "SemesterManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Gọi API phân trang với page và limit
            var responseSemester = await _apiResponse.GetTAsync<List<SemesterDTO>>(
                $"api/Semester/pagination?page={page}&limit={limit}");

            if (responseSemester == null || !responseSemester.IsSuccess || responseSemester.Result == null)
            {
                _logger.LogError("Failed to fetch semesters: {Message}", responseSemester?.Message ?? "Unknown error.");
                return View(new SemesterViewIndexDTO { UserId = userId.Value });
            }

            var pagination = responseSemester.Pagination;

            return View(new SemesterViewIndexDTO
            {
                UserId = userId.Value,
                ListSemesters = responseSemester.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching semesters: {Message}", e.Message);
            return View(new SemesterViewIndexDTO());
        }
    }


    private async Task PopulateSemesterListForViewModel(SemesterViewIndexDTO model, int page = 1, int limit = 5)
    {
        var userId = GetUserId();
        model.UserId = userId ?? 0;

        var response = await _apiResponse.GetTAsync<List<SemesterDTO>>(
            $"api/Semester/pagination?page={page}&limit={limit}");

        if (response != null && response.IsSuccess && response.Result != null)
        {
            model.ListSemesters = response.Result;
            model.Pagination = response.Pagination;
        }
        else
        {
            model.ListSemesters = new List<SemesterDTO>();
            model.Pagination = new PaginationDTO(); // hoặc null
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(SemesterViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SemesterManagement";
            var semesterDTO = model.SemesterDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách semester và phân trang
                await PopulateSemesterListForViewModel(model);

                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSemesterListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            semesterDTO.CreatedBy = userId;


            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(semesterDTO.SemesterName ?? ""), "SemesterName");
            formData.Add(new StringContent(semesterDTO.Description ?? ""), "Description");

            var response = await _apiResponse.PostTAsync<SemesterDTO, object>("api/semester", semesterDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Semester was created successfully!";
                return RedirectToAction("Index", "Semester");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to create semester.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while creating semester.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Edit(SemesterViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SemesterManagement";
            var semesterDTO = model.SemesterDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách semesters
                await PopulateSemesterListForViewModel(model);
                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSemesterListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            semesterDTO.CreatedBy = userId;
            semesterDTO.IsDeleted = false;

            var response = await _apiResponse.PutTAsync<SemesterDTO, object>("api/Semester", semesterDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Semester updated successfully!";
                return RedirectToAction("Index", "Semester");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update semester.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while updating semester.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Delete(SemesterViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SemesterManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSemesterListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            model.SemesterDTO.DeletedBy = userId;

            var semesterId = model.SemesterDTO?.SemesterId ?? 0;
            var endpoint = $"api/Semester?semesterId={semesterId}&userId={userId}";
            var result = await _apiResponse.DeleteAsync<string>(endpoint);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Semester deleted successfully!";
                return RedirectToAction("Index", "Semester");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "Failed to delete semester.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while deleting semester.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSemesterListForViewModel(model);
            return View("Index", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchSemesters(string? keyword, bool? isDeleted)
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

            var query = $"api/Semester/SearchSemesters?keyword={keyword}&isDeleted={isDeleted}";

            var response = await _apiResponse.GetTAsync<List<SemesterDTO>>(query);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search semesters: {Message}", response?.Message ?? "Unknown error.");
                var emptyModel = new SemesterViewIndexDTO
                {
                    UserId = userId.Value,
                    ListSemesters = new List<SemesterDTO>(),
                    Pagination = new PaginationDTO()
                };
                return View("Index", emptyModel);
            }

            var model = new SemesterViewIndexDTO
            {
                UserId = userId.Value,
                ListSemesters = response.Result,
                Pagination = response.Pagination
            };

            ViewBag.Keyword = keyword;
            ViewBag.IsDeleted = isDeleted;

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm hoặc lọc học kỳ.");

            var userId = GetUserId();
            var errorModel = new SemesterViewIndexDTO
            {
                UserId = userId ?? 0,
                ListSemesters = new List<SemesterDTO>(),
                Pagination = new PaginationDTO()
            };

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tìm kiếm học kỳ.";

            return View("Index", errorModel);
        }
    }
}