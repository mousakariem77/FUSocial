using System.Net.Http.Headers;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class StaffController : BaseController
{
    private readonly ApiService _apiService;

    public StaffController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.ActivePage = "CreateStaff";
        return View(new StaffDTO());
    }

    [HttpPost]
    public async Task<IActionResult> Create(StaffDTO staff)
    {
        try
        {
            ViewBag.ActivePage = "CreateStaff";
            // Nếu không upload ảnh, dùng ảnh mặc định
            if (staff.File == null || staff.File.Length == 0)
            {
                var defaultPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "avatar_main.jpg");

                if (System.IO.File.Exists(defaultPath))
                {
                    var stream = new FileStream(defaultPath, FileMode.Open, FileAccess.Read);
                    staff.File = new FormFile(stream, 0, stream.Length, "file", "avatar_main.jpg")
                    {
                        Headers = new HeaderDictionary(),
                        ContentType = "image/jpg"
                    };
                }
                else
                {
                    _logger.LogError("Default avatar not found at: {Path}", defaultPath);
                    TempData["Error"] = "true";
                    TempData["ErrorMessage"] = "Default avatar image not found.";
                    return View(staff);
                }
            }

            var permissionsJson = "";

            switch (staff.Role)
            {
                case "Admin":
                    // Admin
                    permissionsJson = @"{
                        ""canManageUsers"": true,
                        ""canManageContent"": true,
                        ""canManageEvents"": true,
                        ""canAccessAnalytics"": true,
                        ""canModifyRoles"": true,
                        ""canDeleteAnyPost"": true,
                        ""canApproveContent"": true
                    }";

                    break;

                case "Staff_Content":
                    permissionsJson = @"{
                        ""canManageUsers"": false,
                        ""canManageContent"": true,
                        ""canManageEvents"": false,
                        ""canAccessAnalytics"": true,
                        ""canModifyRoles"": false,
                        ""canDeleteAnyPost"": false,
                        ""canApproveContent"": true
                    }";

                    break;

                case "Staff_Event":
                    permissionsJson = @"{
                        ""canManageUsers"": false,
                        ""canManageContent"": false,
                        ""canManageEvents"": true,
                        ""canAccessAnalytics"": false,
                        ""canModifyRoles"": false,
                        ""canDeleteAnyPost"": false,
                        ""canApproveContent"": false
                    }";

                    break;

                default:
                    permissionsJson = "{}";
                    break;
            }


            // Tạo form data để gửi qua API
            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(staff.FullName ?? ""), "FullName");
            formData.Add(new StringContent(staff.Username ?? ""), "Username");
            formData.Add(new StringContent(staff.Password ?? ""), "Password");
            formData.Add(new StringContent(staff.Email ?? ""), "Email");
            formData.Add(new StringContent(staff.PhoneNumber ?? ""), "PhoneNumber");
            formData.Add(new StringContent(staff.DateOfBirth?.ToString("yyyy-MM-dd") ?? ""), "DateOfBirth");
            formData.Add(new StringContent(staff.Gender ?? ""), "Gender");
            formData.Add(new StringContent(staff.Location ?? ""), "Location");
            formData.Add(new StringContent(staff.Role ?? "Admin"), "Role");
            formData.Add(new StringContent(permissionsJson), "Permissions");
            formData.Add(new StringContent(staff.IsActive.ToString().ToLower()), "IsActive");

            var fileContent = new StreamContent(staff.File.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(staff.File.ContentType);
            formData.Add(fileContent, "File", staff.File.FileName);

            // Gửi lên API tạo staff
            var response = await _apiResponse.PostMultipartAsync<object>("api/admin/create_staff", formData);

            if (response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Staff was created successfully!";
                TempData["RedirectUrl"] = Url.Action("Staff", "Admin"); // Hoặc viết "/Admin/Staff"
                return View();
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Failed to create staff.";
            return View(staff);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during staff creation.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return View(staff);
        }
    }


    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        try
        {
            ViewBag.ActivePage = "StaffManagement";
            var currentUserId = GetUserId();
            var adminId = id.HasValue && id != currentUserId ? id.Value : currentUserId;
            var response = await _apiResponse.GetTAsync<StaffDTO>($"api/Admin/{adminId}");
            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Staff not found.";
            return RedirectToAction("Staff", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving staff details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("Staff", "Admin");
        }
    }


    [HttpGet]
    public async Task<IActionResult> ExportToExcel(int id)
    {
        ViewBag.ActivePage = "StaffManagement";
        var response = await _apiResponse.GetTAsync<StaffDTO>($"api/Admin/{id}");
        if (response == null || response.Result == null) return NotFound();

        var staff = response.Result;

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Staff Information");

        // Header
        worksheet.Cell("A1").Value = "Field";
        worksheet.Cell("B1").Value = "Value";
        worksheet.Range("A1:B1").Style.Font.Bold = true;
        worksheet.Range("A1:B1").Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
        worksheet.Columns("A:B").AdjustToContents();
        worksheet.Column(1).Width = Math.Max(worksheet.Column(1).Width, 25);
        worksheet.Column(2).Width = Math.Max(worksheet.Column(2).Width, 80);

        // Dữ liệu
        var data = new List<(string Field, string? Value)>
        {
            ("Admin ID", staff.AdminId.ToString()),
            ("Full Name", staff.FullName),
            ("Username", staff.Username),
            ("Email", staff.Email),
            ("Phone Number", staff.PhoneNumber),
            ("Gender", staff.Gender),
            ("Date of Birth", staff.DateOfBirth?.ToString("dd/MM/yyyy")),
            ("Location", staff.Location),
            ("Role", staff.Role),
            ("Is Active", staff.IsActive ? "Yes" : "No"),
            ("Created At", staff.CreatedAt?.ToString("dd/MM/yyyy HH:mm:ss"))
        };

        var row = 2;
        foreach (var (field, value) in data)
        {
            worksheet.Cell(row, 1).Value = field;
            worksheet.Cell(row, 2).Value = value ?? "-";
            row++;
        }

        // Border formatting
        worksheet.Range($"A1:B{row - 1}").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        worksheet.Range($"A1:B{row - 1}").Style.Border.InsideBorder = XLBorderStyleValues.Dotted;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Staff_{staff.Username}_Profile.xlsx"
        );
    }


    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            ViewBag.ActivePage = "StaffManagement";
            var response = await _apiResponse.GetTAsync<EditStaffDTO>($"api/Admin/{id}");
            if (response.IsSuccess && response.Result != null) return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Không tìm thấy nhân sự.";
            return RedirectToAction("Staff", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi load Edit.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Đã xảy ra lỗi không mong muốn.";
            return RedirectToAction("Staff", "Admin");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditStaffDTO model)
    {
        try
        {
            ViewBag.ActivePage = "StaffManagement";
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                _logger.LogWarning("ModelState invalid: {Errors}", string.Join(" | ", errors));
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid input. Please review the entered information.";
                return View(model);
            }

            var permissionsJson = "";

            switch (model.Role)
            {
                case "Admin":
                    // Admin
                    permissionsJson = @"{
                            ""canManageUsers"": true,
                            ""canManageContent"": true,
                            ""canManageEvents"": true,
                            ""canAccessAnalytics"": true,
                            ""canModifyRoles"": true,
                            ""canDeleteAnyPost"": true,
                            ""canApproveContent"": true
                        }";

                    break;

                case "Staff_Content":
                    permissionsJson = @"{
                            ""canManageUsers"": false,
                            ""canManageContent"": true,
                            ""canManageEvents"": false,
                            ""canAccessAnalytics"": true,
                            ""canModifyRoles"": false,
                            ""canDeleteAnyPost"": false,
                            ""canApproveContent"": true
                        }";

                    break;

                case "Staff_Event":
                    permissionsJson = @"{
                            ""canManageUsers"": false,
                            ""canManageContent"": false,
                            ""canManageEvents"": true,
                            ""canAccessAnalytics"": false,
                            ""canModifyRoles"": false,
                            ""canDeleteAnyPost"": false,
                            ""canApproveContent"": false
                        }";

                    break;

                default:
                    permissionsJson = "{}";
                    break;
            }

            var formData = new MultipartFormDataContent();

            formData.Add(new StringContent(model.AdminId.ToString()), "AdminId");
            formData.Add(new StringContent(model.FullName ?? ""), "FullName");
            formData.Add(new StringContent(model.Username ?? ""), "Username");
            formData.Add(new StringContent(model.Email ?? ""), "Email");
            formData.Add(new StringContent(model.PhoneNumber ?? ""), "PhoneNumber");
            formData.Add(new StringContent(model.DateOfBirth?.ToString("yyyy-MM-dd") ?? ""), "DateOfBirth");
            formData.Add(new StringContent(model.Gender ?? ""), "Gender");
            formData.Add(new StringContent(model.Location ?? ""), "Location");
            formData.Add(new StringContent(model.Role ?? ""), "Role");
            formData.Add(new StringContent(permissionsJson), "Permissions");
            formData.Add(new StringContent(model.IsActive.ToString().ToLower()), "IsActive");

            if (model.File != null && model.File.Length > 0)
            {
                var fileContent = new StreamContent(model.File.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(model.File.ContentType);
                formData.Add(fileContent, "File", model.File.FileName);
            }

            var response =
                await _apiResponse.PutFileAsync<MultipartFormDataContent, EditStaffDTO>("api/Admin/update_staff",
                    formData);

            if (response.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Staff information was successfully updated!";
                TempData["RedirectUrl"] = Url.Action("Staff", "Admin");
                return View();
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = $"Update failed: {response.Message ?? "An unknown error occurred."}";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while updating staff profile.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while updating the staff.";
            return View(model);
        }
    }
}