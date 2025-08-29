using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class SubjectController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<SubjectController> _logger;
    private readonly TokenHelper _tokenHelper;

    public SubjectController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<SubjectController> logger)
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
            ViewBag.ActivePage = "SubjectManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Gọi API phân trang với page và limit
            var responseSubject = await _apiResponse.GetTAsync<List<SubjectDTO>>(
                $"api/Subject/pagination?page={page}&limit={limit}");

            var majorsResponse = await _apiResponse.GetTAsync<List<MajorDTO>>("api/Major");
            var semestersResponse = await _apiResponse.GetTAsync<List<SemesterDTO>>("api/Semester");


            if (responseSubject == null || !responseSubject.IsSuccess || responseSubject.Result == null)
            {
                _logger.LogError("Failed to fetch subjects: {Message}", responseSubject?.Message ?? "Unknown error.");
                return View(new SubjectViewIndexDTO { UserId = userId.Value });
            }

            var pagination = responseSubject.Pagination;

            return View(new SubjectViewIndexDTO
            {
                UserId = userId.Value,
                ListSubjects = responseSubject.Result,
                Pagination = pagination,
                ListMajors = majorsResponse?.Result ?? new List<MajorDTO>(),
                ListSemesters = semestersResponse?.Result ?? new List<SemesterDTO>()
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching subjects: {Message}", e.Message);
            return View(new SubjectViewIndexDTO());
        }
    }

    private async Task PopulateSubjectListForViewModel(SubjectViewIndexDTO model, int page = 1, int limit = 5)
    {
        var userId = GetUserId();
        model.UserId = userId ?? 0;

        var response = await _apiResponse.GetTAsync<List<SubjectDTO>>(
            $"api/Subject/pagination?page={page}&limit={limit}");

        if (response != null && response.IsSuccess && response.Result != null)
        {
            model.ListSubjects = response.Result;
            model.Pagination = response.Pagination;
        }
        else
        {
            model.ListSubjects = new List<SubjectDTO>();
            model.Pagination = new PaginationDTO();
        }
    }


    [HttpPost]
    public async Task<IActionResult> Create(SubjectViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SubjectManagement";
            var subjectDTO = model.SubjectDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered subject information.";

                await PopulateSubjectListForViewModel(model);
                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSubjectListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            subjectDTO.CreatedBy = userId;


            var response = await _apiResponse.PostTAsync<SubjectDTO, object>("api/Subject", subjectDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Subject was created successfully!";
                return RedirectToAction("Index", "Subject");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to create subject.";

            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while creating subject.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Edit(SubjectViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SubjectManagement";
            var subjectDTO = model.SubjectDTO;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the entered information.";

                // 🔁 Load lại danh sách subjects nếu ModelState không hợp lệ
                await PopulateSubjectListForViewModel(model);
                return View("Index", model);
            }

            // Lấy ID người dùng đang đăng nhập
            var userId = GetUserId();
            if (userId == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSubjectListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            subjectDTO.CreatedBy = userId;
            subjectDTO.IsDeleted = false;

            var response = await _apiResponse.PutTAsync<SubjectDTO, object>("api/Subject", subjectDTO);

            if (response != null && response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Subject updated successfully!";
                return RedirectToAction("Index", "Subject");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update subject.";

            // 🔁 Load lại dữ liệu nếu cập nhật thất bại
            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while updating subject.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
    }


    [HttpPost]
    public async Task<IActionResult> Delete(SubjectViewIndexDTO model)
    {
        try
        {
            ViewBag.ActivePage = "SubjectManagement";
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User is not authenticated.";
                await PopulateSubjectListForViewModel(model);
                return View("Index", model);
            }

            // Gán vào CreatedBy
            model.SubjectDTO.DeletedBy = userId;

            var subjectId = model.SubjectDTO?.SubjectId ?? 0;
            var endpoint = $"api/Subject?subjectId={subjectId}&userId={userId}";
            var result = await _apiResponse.DeleteAsync<string>(endpoint);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Subject deleted successfully!";
                return RedirectToAction("Index", "Subject");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "Failed to delete subject.";

            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while deleting subject.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateSubjectListForViewModel(model);
            return View("Index", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchSubjects(string? keyword, bool? isDeleted)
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

            var query = $"api/Subject/SearchSubjects?keyword={keyword}&isDeleted={isDeleted}";

            var response = await _apiResponse.GetTAsync<List<SubjectDTO>>(query);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search subjects: {Message}", response?.Message ?? "Unknown error.");
                var emptyModel = new SubjectViewIndexDTO
                {
                    UserId = userId.Value,
                    ListSubjects = new List<SubjectDTO>(),
                    ListSemesters = new List<SemesterDTO>(),
                    ListMajors = new List<MajorDTO>(),
                    Pagination = new PaginationDTO()
                };
                return View("Index", emptyModel);
            }

            // Lấy thêm danh sách học kỳ và ngành để đổ ra view nếu cần
            var semesters = await _apiResponse.GetTAsync<List<SemesterDTO>>("api/Semester/GetAll");
            var majors = await _apiResponse.GetTAsync<List<MajorDTO>>("api/Major/GetAll");

            var model = new SubjectViewIndexDTO
            {
                UserId = userId.Value,
                ListSubjects = response.Result,
                ListSemesters = semesters?.Result ?? new List<SemesterDTO>(),
                ListMajors = majors?.Result ?? new List<MajorDTO>(),
                Pagination = response.Pagination
            };

            ViewBag.Keyword = keyword;
            ViewBag.IsDeleted = isDeleted;

            return View("Index", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm hoặc lọc môn học.");

            var userId = GetUserId();
            var errorModel = new SubjectViewIndexDTO
            {
                UserId = userId ?? 0,
                ListSubjects = new List<SubjectDTO>(),
                ListSemesters = new List<SemesterDTO>(),
                ListMajors = new List<MajorDTO>(),
                Pagination = new PaginationDTO()
            };

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tìm kiếm môn học.";

            return View("Index", errorModel);
        }
    }
}