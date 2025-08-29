using System.Text.Json;
using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class ReportController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ApiService _apiService;
    private readonly ILogger<PostController> _logger;
    private readonly TokenHelper _tokenHelper;

    public ReportController(
        ApiService apiService,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<PostController> logger)
    {
        _apiService = apiService;
        _apiResponse = apiResponse;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    private int? GetUserId()
    {
        var token = Request.Cookies["AuthToken"];
        if (string.IsNullOrEmpty(token)) return null;

        var userId = _tokenHelper.GetIdFromToken(token);
        return userId;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReport([FromBody] ReportViewModel model)
    {
        try
        {
            _logger.LogInformation("Received report request: {TargetType} {TargetId}, Reason length: {ReasonLength}",
                model.TargetType, model.TargetId, model.Reason?.Length ?? 0);

            var userId = GetUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated when trying to submit report");
                return Json(new { isSuccess = false, message = "Please log in to report content" });
            }

            if (string.IsNullOrWhiteSpace(model.Reason) || model.Reason.Length < 10)
            {
                _logger.LogWarning("Report reason too short: {Length} characters", model.Reason?.Length ?? 0);
                return Json(new
                {
                    isSuccess = false,
                    message = "Please provide a detailed reason for your report (at least 10 characters)"
                });
            }

            var reportDto = new CreateReportDTO
            {
                TargetType = model.TargetType,
                DocumentId = model.DocumentId,
                TargetId = model.TargetId,
                Reason = model.Reason,
                GroupId = model.GroupId
            };

            _logger.LogInformation("Sending report to API: {TargetType} {TargetId}", model.TargetType, model.TargetId);

            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.PostTAsync<CreateReportDTO, ReportBasicInfo>("api/Report", reportDto);

            _logger.LogInformation("API response - Success: {Success}, Message: {Message}",
                response.IsSuccess, response.Message);

            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully created report: ReportId={ReportId}", response.Result.ReportId);

                return Json(new
                {
                    isSuccess = true, // ✅ Fixed: Use consistent property name
                    message = response.Message ?? "Report submitted successfully",
                    report = new
                    {
                        reportId = response.Result.ReportId,
                        targetType = response.Result.TargetType,
                        targetId = response.Result.TargetId,
                        DocumentId = response.Result.DocumentId,
                        reason = response.Result.Reason,
                        status = response.Result.Status,
                        createdAt = response.Result.CreatedAt
                    }
                });
            }

            return Json(new
            {
                isSuccess = false, // ✅ Fixed: Use consistent property name
                message = response.Message ?? "Failed to submit report. Please try again later."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting report for {TargetType} {TargetId}",
                model.TargetType, model.TargetId);

            return Json(new { isSuccess = false, message = $"An error occurred: {ex.Message}" });
        }
    }


    [HttpGet]
    public async Task<IActionResult> GetMyReports(int page = 1, int pageSize = 10)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to view your reports" });

        try
        {
            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.GetTAsync<List<ReportBasicInfo>>(
                $"api/Report/user/{userId}?page={page}&pageSize={pageSize}");

            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully retrieved {Count} reports for user {UserId}",
                    response.Result.Count, userId);

                return Json(new
                {
                    success = true,
                    reports = response.Result,
                    message = response.Message
                });
            }

            return Json(new
            {
                success = false,
                message = response.Message ?? "Failed to load report list"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reports for user: {UserId}", userId);
            return Json(new { success = false, message = $"Error loading reports: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetReportsByTarget(string targetType, long targetId)
    {
        try
        {
            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.GetTAsync<List<ReportBasicInfo>>(
                $"api/Report/target/{targetType}/{targetId}");

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    reports = response.Result,
                    count = response.Result.Count
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Failed to load reports"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reports for target: {TargetType} {TargetId}", targetType, targetId);
            return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
        }
    }

    [HttpPut]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReportStatus(long reportId, [FromBody] UpdateReportStatusViewModel model)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var updateDto = new UpdateReportStatusDTO
            {
                Status = model.Status,
                HandlerId = userId.Value
            };

            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.PutTAsync<UpdateReportStatusDTO, ReportBasicInfo>(
                $"api/Report/{reportId}/status", updateDto);

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Report status updated successfully",
                    report = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error updating report status"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating report status");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReport(long reportId)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.DeleteTAsync<object>($"api/Report/{reportId}");

            if (response.IsSuccess)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Report deleted successfully"
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error deleting report"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting report");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> CheckReportStatus(string targetType, long targetId)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { hasReported = false });

        try
        {
            // ✅ Use ApiResponse with ResponseDTO pattern
            var response = await _apiResponse.GetTAsync<List<ReportBasicInfo>>(
                $"api/Report/target/{targetType}/{targetId}");

            if (response.IsSuccess && response.Result != null)
            {
                var hasReported = response.Result.Any(r => r.ReporterId == userId.Value);
                return Json(new { hasReported });
            }

            return Json(new { hasReported = false });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking report status");
            return Json(new { hasReported = false });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportMemberGroup(CreateReportDTO model)
    {
        try
        {
            // ✅ Validate input data
            if (!ModelState.IsValid)
            {
                foreach (var state in ModelState)
                    TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please fill in all required fields with valid content.";
                return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
            }

            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You must be logged in to report a member.";
                return RedirectToAction("Login", "Auth");
            }

            // 📦 Send data to API
            var reportDto = new
            {
                TargetType = "MemberGroup",
                model.TargetId,
                Reporter = userId,
                model.GroupId,
                model.Reason
            };

            var response = await _apiService.PostAsync("api/report", reportDto);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                using var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;

                var success = root.GetProperty("success").GetBoolean();
                var message = root.GetProperty("message").GetString();

                if (success)
                {
                    TempData["Success"] = "true";
                    TempData["SuccessMessage"] = message ?? "Report submitted successfully!";
                    return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
                }

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = message ?? "Failed to submit report.";
            }
            else
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Report API error response: {Content}", content);

                using var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;
                var message = root.GetProperty("message").GetString();

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = message ?? "An error occurred while submitting the report.";
            }

            return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error in ReportMemberGroup. TargetUserId={TargetUserId}, GroupId={GroupId}",
                model.TargetId, model.GroupId);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unexpected error occurred. Please try again later.";

            return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportGroup(CreateReportDTO model)
    {
        try
        {
            // ✅ Validate input data
            if (!ModelState.IsValid)
            {
                foreach (var state in ModelState)
                    TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please fill in all required fields with valid content.";
                return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
            }

            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You must be logged in to report a group.";
                return RedirectToAction("Login", "Auth");
            }

            // 📦 Send data to API
            var reportDto = new
            {
                TargetType = "Group",
                model.TargetId,
                Reporter = userId,
                model.GroupId,
                model.Reason
            };

            var response = await _apiService.PostAsync("api/report", reportDto);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                using var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;

                var success = root.GetProperty("success").GetBoolean();
                var message = root.GetProperty("message").GetString();

                if (success)
                {
                    TempData["Success"] = "true";
                    TempData["SuccessMessage"] = message ?? "Report submitted successfully!";
                    return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
                }

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = message ?? "Failed to submit report.";
            }
            else
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Report API error response: {Content}", content);

                using var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;
                var message = root.GetProperty("message").GetString();

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = message ?? "An error occurred while submitting the report.";
            }

            return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error in ReportGroup. TargetGroupId={TargetGroupId}",
                model.TargetId);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unexpected error occurred. Please try again later.";

            return RedirectToAction("DetailUser", "Group", new { id = model.GroupId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GroupDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportGroup";
            // Call API to get ReportDetailDTO (contains Report + TargetGroup if it's a Group report)
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                // Pass the DTO directly to the view to handle displaying both report and group info
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Group report not found.";
            return RedirectToAction("ReportGroup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving group report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportGroup");
        }
    }

    [HttpGet]
    public async Task<IActionResult> UserDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportAccount";
            // Call API to get ReportDetailDTO (contains Report + TargetUser if it's a User report)
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "User report not found.";
            return RedirectToAction("ReportAccount");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving user report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportAccount");
        }
    }

    [HttpGet]
    public async Task<IActionResult> PostDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportPost";
            // Call API to get ReportDetailDTO (contains Report + TargetPost if it's a Post report)
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Post report not found.";
            return RedirectToAction("ReportPost");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving post report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportPost");
        }
    }

    [HttpGet]
    public async Task<IActionResult> CommentDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportComment";
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Comment report not found.";
            return RedirectToAction("ReportGroup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving comment report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportGroup");
        }
    }

    [HttpGet]
    public async Task<IActionResult> MemberGroupDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportMemberGroup";
            // Call API to get ReportDetailDTO (contains Report + TargetMember if it's a MemberGroup report)
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Member group report not found.";
            return RedirectToAction("ReportMemberGroup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving member group report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportMemberGroup");
        }
    }


    [HttpGet]
    public async Task<IActionResult> DocumentDetails(long id)
    {
        try
        {
            ViewBag.ActivePage = "ReportDocument";
            // Call API to get ReportDetailDTO (contains Report + TargetUser if it's a User report)
            var response = await _apiResponse.GetTAsync<ReportDetailDTO>($"api/Report/{id}");

            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "User report not found.";
            return RedirectToAction("ReportAccount");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving user report details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("ReportAccount");
        }
    }
}