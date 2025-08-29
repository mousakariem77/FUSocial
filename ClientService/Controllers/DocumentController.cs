using System.Net.Http.Headers;
using System.Text.Json;
using ClientService.DTO;
using ClientService.Models;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class DocumentController : BaseController
{
    private readonly ApiService _apiService;

    public DocumentController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    public async Task<IActionResult> IndexUser()
    {
        try
        {
            // Lấy danh sách tất cả documents
            var allDocuments = await _apiResponse.GetListAsync<DocumentDTO>("api/document");
            var currentUserId = GetUserId();

            // Filter documents based on privacy:
            // - Public documents: visible to everyone
            // - Private documents: only visible to the owner
            var documents = allDocuments.Where(doc =>
                doc.Visibility == "Public" || // Public documents
                doc.UserId == currentUserId // Private documents owned by current user
            ).ToList();

            // Lấy danh sách subjects
            var subjects = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");
            ViewBag.Subjects = subjects ?? new List<SubjectDTO>();

            foreach (var doc in documents)
            {
                try
                {
                    // Xử lý rating
                    var ratingResponse = await _apiResponse.GetTAsync<DocumentAverageRatingDTO>(
                        $"api/DocumentRating/document/{doc.DocumentId}");
                    if (ratingResponse?.Result != null)
                    {
                        doc.AverageRating = ratingResponse.Result.AverageRating;
                        doc.Ratings = ratingResponse.Result.Ratings ?? new List<DocumentRatingDTO>();
                    }
                    else
                    {
                        doc.AverageRating = null;
                        doc.Ratings = new List<DocumentRatingDTO>();
                        _logger.LogWarning($"No ratings found for document {doc.DocumentId}");
                    }

                    // Ownership check
                    doc.CanEdit = doc.UserId == currentUserId;
                    doc.CanDelete = doc.UserId == currentUserId;

                    // Get Major name
                    if (doc.MajorId != null && doc.MajorId > 0)
                    {
                        var major = await _apiResponse.GetTAsync<MajorDTO>($"api/major/{doc.MajorId}");
                        doc.MajorName = major?.Result?.MajorName ?? "Unknown Major";
                    }

                    // Get Semester name
                    if (doc.SemesterId != null && doc.SemesterId > 0)
                    {
                        var semester = await _apiResponse.GetTAsync<SemesterDTO>($"api/semester/{doc.SemesterId}");
                        doc.SemesterName = semester?.Result?.SemesterName ?? "Unknown Semester";
                    }
                }
                catch (Exception docEx)
                {
                    _logger.LogWarning(docEx, $"Error processing document {doc.DocumentId}");
                }
            }

            ViewBag.CurrentUserId = currentUserId;
            return View("IndexUser", documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document list");
            ViewBag.Subjects = new List<SubjectDTO>();
            return View(new List<DocumentDTO>());
        }
    }


    [HttpGet]
    public async Task<IActionResult> Preview(Guid id)
    {
        try
        {
            var response = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");

            if (response?.Result == null)
            {
                TempData["Error"] = "Document not found.";
                return RedirectToAction("IndexUser");
            }

            var document = response.Result;
            var fileUrl = document.FilePath;

            if (string.IsNullOrEmpty(fileUrl))
            {
                TempData["Error"] = "This document does not have a file path.";
                return RedirectToAction("IndexUser");
            }

            var extension = Path.GetExtension(fileUrl)?.ToLower(); // e.g. ".pdf"
            var fileType = extension?.TrimStart('.') ?? ""; // e.g. "pdf"

            ViewBag.FileUrl = fileUrl;
            ViewBag.FileType = fileType;
            ViewBag.FileName = document.Title;

            _logger.LogInformation("Previewing document ID: {DocumentId}, Title: {Title}", document.DocumentId,
                document.Title);
            return View(document);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while previewing document ID: {DocumentId}", id);
            TempData["Error"] = "An error occurred while loading the document.";
            return RedirectToAction("IndexUser");
        }
    }

    [HttpPost]
    public async Task<IActionResult> RateDocument(DocumentRatingDTO dto)
    {
        try
        {
            // Get user information from token
            var userId = GetUserId();
            if (userId == 0)
            {
                TempData["Error"] = "You need to login to rate documents.";
                return RedirectToAction("IndexUser");
            }

            // Assign user information to DTO
            dto.UserId = userId;

            // Send document rating request
            var response = await _apiService.PostAsync("api/DocumentRating", dto);

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Rating submitted successfully!";
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(); // Read response content
                TempData["Error"] = $"Error submitting rating: {errorContent}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting rating from client");
            TempData["Error"] = "A system error occurred.";
        }

        return RedirectToAction("IndexUser");
    }

    public async Task<IActionResult> GetContent(Guid id)
    {
        try
        {
            _logger.LogInformation("Starting to get document content ID: {DocumentId}", id);

            if (id == Guid.Empty)
            {
                _logger.LogWarning("Invalid DocumentId: {DocumentId}", id);
                return Json(new { success = false, message = "Invalid document ID" });
            }

            var url = $"api/document/content/{id}";
            _logger.LogInformation("Calling API: {Url}", url);

            // Try calling API directly to get raw response
            using var httpClient = new HttpClient();
            httpClient.BaseAddress = new Uri("http://localhost:9999/");

            var rawResponse = await httpClient.GetAsync(url);
            var rawContent = await rawResponse.Content.ReadAsStringAsync();

            _logger.LogInformation("Raw API Response Status: {StatusCode}", rawResponse.StatusCode);
            _logger.LogInformation("Raw API Response Content: {Content}", rawContent);

            if (rawResponse.IsSuccessStatusCode)
                // Try parsing JSON directly
                try
                {
                    var jsonDocument = JsonDocument.Parse(rawContent);
                    var rootElement = jsonDocument.RootElement;

                    _logger.LogInformation("JSON Root Element Kind: {Kind}", rootElement.ValueKind);

                    if (rootElement.ValueKind == JsonValueKind.Object)
                    {
                        var properties = new Dictionary<string, object>();

                        foreach (var property in rootElement.EnumerateObject())
                        {
                            _logger.LogInformation("JSON Property: {Name} = {Value}",
                                property.Name, property.Value.ToString());

                            switch (property.Value.ValueKind)
                            {
                                case JsonValueKind.String:
                                    properties[property.Name] = property.Value.GetString();
                                    break;
                                case JsonValueKind.Number:
                                    properties[property.Name] = property.Value.GetDecimal();
                                    break;
                                case JsonValueKind.True:
                                case JsonValueKind.False:
                                    properties[property.Name] = property.Value.GetBoolean();
                                    break;
                                default:
                                    properties[property.Name] = property.Value.ToString();
                                    break;
                            }
                        }

                        return Json(properties);
                    }

                    return Json(new
                    {
                        success = false,
                        message = "Response is not a JSON object",
                        rawContent
                    });
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogError(jsonEx, "JSON parsing error");
                    return Json(new
                    {
                        success = false,
                        message = "Error parsing JSON response",
                        rawContent,
                        error = jsonEx.Message
                    });
                }

            return Json(new
            {
                success = false,
                message = $"API returned error: {rawResponse.StatusCode}",
                content = rawContent
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document content from API - DocumentId: {DocumentId}", id);
            return Json(new
            {
                success = false,
                message = "An error occurred while loading content",
                error = ex.Message
            });
        }
    }


    public async Task<IActionResult> DetailUser(Guid id)
    {
        try
        {
            var response = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");
            ViewBag.CurrentUserId = GetUserId();
            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to fetch document details: {Message}",
                    response.Message ?? "An unexpected error occurred.");
                return RedirectToAction("NotFound", "Error");
            }

            return View(response.Result);
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching document details: {Message}", e.Message);
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpGet]
    public async Task<IActionResult> CreateUser()
    {
        var subjectList = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");
        Console.WriteLine(JsonSerializer.Serialize(subjectList));

        var activeSubjects = subjectList.Where(s => !s.IsDeleted.Value).ToList();

        if (!activeSubjects.Any()) ViewBag.SubjectMessage = "No subjects available.";

        ViewBag.Subjects = activeSubjects;
        return View(new DocumentDTO());
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(DocumentDTO documentDTO, IFormFile file)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogError("User authentication failed. Unable to retrieve UserId.");
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User not authenticated.";
                return RedirectToAction("IndexUser");
            }

            documentDTO.UserId = Convert.ToInt32(userId);
            _logger.LogInformation("Document created by User ID: {UserId}", documentDTO.UserId);

            if (file != null && file.Length > 0)
            {
                documentDTO.FilePath = file.FileName;

                const long maxFileSize = 7 * 1024 * 1024; // 7MB in bytes

                if (file.Length > maxFileSize)
                {
                    TempData["Error"] = "true";
                    TempData["ErrorMessage"] =
                        $"File size too large! The file size is {file.Length / (1024.0 * 1024.0):F2} MB, which exceeds the 7 MB limit.";

                }

            }
            var response =
                await _apiResponse.PostTWithFileAsync<DocumentDTO, object>("api/document", documentDTO, file);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to create document: {Message}", response?.Message ?? "Unexpected error.");

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response?.Message ?? "Failed to create document.";

                return RedirectToAction("IndexUser"); // vẫn giữ nguyên flow nếu lỗi, không chuyển hướng
            }

            TempData["Success"] = "true";
            TempData["SuccessMessage"] = "Document created successfully!";
            //TempData["RedirectUrl"] = Url.Action("Index", "Document"); // Hoặc viết "/Admin/Staff"
            return RedirectToAction("IndexUser");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while creating a document");

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while creating the document.";

            return RedirectToAction("IndexUser");
        }
    }



    [HttpGet]
    public async Task<IActionResult> EditUser(Guid id)
    {
        // Get document by id
        var response = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");
        if (!response.IsSuccess || response.Result == null) return NotFound();

        // Get Subject list using GetListAsync
        var subjectList = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");
        Console.WriteLine(JsonSerializer.Serialize(subjectList));

        // Pass Subject list to ViewBag
        ViewBag.Subjects = subjectList.Where(s => !s.IsDeleted.Value).ToList();

        return View(response.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(Guid id, DocumentDTO documentDto, IFormFile file)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(documentDto.Title))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Title cannot be empty.";

                var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
                ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
                return RedirectToAction("IndexUser");
            }

            var userId = GetUserId();
            if (userId == null)
            {
                _logger.LogError("User authentication failed. Unable to retrieve UserId.");
                return Unauthorized("User not authenticated.");
            }

            var originalResponse = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");
            if (!originalResponse.IsSuccess || originalResponse.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to load original document data.";

                var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
                ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
                return RedirectToAction("IndexUser");
            }

            var original = originalResponse.Result;

            var merged = new DocumentDTO
            {
                Title = !string.IsNullOrWhiteSpace(documentDto.Title) ? documentDto.Title : original.Title,
                Description = !string.IsNullOrWhiteSpace(documentDto.Description)
                    ? documentDto.Description
                    : original.Description,
                SubjectId = documentDto.SubjectId ?? original.SubjectId,
                Visibility = !string.IsNullOrWhiteSpace(documentDto.Visibility)
                    ? documentDto.Visibility
                    : original.Visibility,
                FilePath = original.FilePath,
                FileType = original.FileType,
                UpdatedBy = original.UpdatedBy,
                DeletedBy = original.DeletedBy,
                DeletedByName = original.DeletedByName,
                IsDeleted = original.IsDeleted,
                Status = original.Status,
                UserId = original.UserId
            };

            _logger.LogInformation("Sending document update request: {DocumentId} by User: {UserId}", id, userId);

            using var formData = new MultipartFormDataContent();

            formData.Add(new StringContent(merged.Title), "Title");
            if (!string.IsNullOrEmpty(merged.Description))
                formData.Add(new StringContent(merged.Description), "Description");
            if (merged.SubjectId.HasValue)
                formData.Add(new StringContent(merged.SubjectId.ToString()), "SubjectId");
            if (!string.IsNullOrEmpty(merged.Visibility))
                formData.Add(new StringContent(merged.Visibility), "Visibility");

            formData.Add(new StringContent(merged.FilePath), "FilePath");
            formData.Add(new StringContent(merged.FileType), "FileType");
            formData.Add(new StringContent(merged.UpdatedBy.ToString()), "UpdatedBy");

            if (merged.IsDeleted.HasValue)
                formData.Add(new StringContent(merged.IsDeleted.Value.ToString()), "IsDeleted");
            if (!string.IsNullOrEmpty(merged.Status))
                formData.Add(new StringContent(merged.Status), "Status");
            if (merged.DeletedBy.HasValue)
                formData.Add(new StringContent(merged.DeletedBy.Value.ToString()), "DeletedBy");

            if (file != null && file.Length > 0)
            {
                var fileContent = new StreamContent(file.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                formData.Add(fileContent, "file", file.FileName);
            }
            else
            {
                formData.Add(new StringContent(""), "noFileUpdate");
            }

            var response =
                await _apiResponse.PutTAsync<MultipartFormDataContent, DocumentDTO>($"api/document/{id}", formData);

            if (response.IsSuccess)
            {
                _logger.LogInformation("Document update successful: {DocumentId} by User: {UserId}", id, userId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Document updated successfully.";
                return RedirectToAction("IndexUser", new { id });
            }

            {
                _logger.LogWarning("Document update failed: {Message}", response.Message);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response.Message ?? "Unable to update document.";

                var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
                ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
                return RedirectToAction("IndexUser");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating document: {DocumentId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";

            var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
            ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
            return RedirectToAction("IndexUser");
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid document ID.";
                return RedirectToAction("IndexUser");
            }

            var userId = GetUserId();
            if (userId == 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please login to perform this function.";
                return RedirectToAction("Login", "Auth");
            }

            var url = $"api/Document/{id}?userId={userId}";
            var result = await _apiService.DeleteJsonAsync<ResponseDTO<object>>(url);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Document deleted successfully!";
                return RedirectToAction("IndexUser", "Document");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "An error occurred while deleting the document.";
            return RedirectToAction("IndexUser", "Document");

            //return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = $"Unexpected error: {ex.Message}";
            return RedirectToAction("IndexUser");
        }
    }


    public async Task<IActionResult> Search(string? searchTerm, long? SubjectId)
    {
        try
        {
            var currentUserId = GetUserId();

            // Lấy danh sách môn học để hiển thị combobox
            var subjects = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");
            ViewBag.Subjects = subjects ?? new List<SubjectDTO>();

            // Lưu lại các filter đã chọn để hiển thị lại trong View
            ViewBag.SelectedSubjectId = SubjectId;
            ViewBag.SearchTerm = searchTerm;

            _logger.LogInformation("Search parameters - SearchTerm: {SearchTerm}, SubjectId: {SubjectId}",
                searchTerm ?? "null", SubjectId?.ToString() ?? "null");

            // Nếu không có từ khóa và không chọn subjectId thì trả về tất cả documents
            if (string.IsNullOrWhiteSpace(searchTerm) && (SubjectId == null || SubjectId == 0))
            {
                _logger.LogInformation("No search parameters provided, returning all documents");
                return await IndexUser(); // Trả về tất cả documents thay vì list rỗng
            }

            // ✅ Sửa lại: Xây dựng query parameters theo đúng API endpoint
            var queryParams = new List<string>();

            // Dựa vào API endpoint bạn cung cấp, API nhận 'keyword', không phải 'searchTerm'
            if (!string.IsNullOrWhiteSpace(searchTerm)) queryParams.Add($"keyword={Uri.EscapeDataString(searchTerm)}");

            if (SubjectId.HasValue && SubjectId.Value > 0) queryParams.Add($"subjectId={SubjectId.Value}");

            // ✅ Thêm các tham số mặc định theo API
            queryParams.Add("isDeleted=false");


            var query = string.Join("&", queryParams);

            // ✅ Sửa endpoint để khớp với API
            var endpoint = "api/Document/search";

            _logger.LogInformation("Calling API with endpoint: {Endpoint}?{Query}", endpoint, query);

            // ✅ CÁCH 1: Sử dụng GetTAsync
            var response = await _apiResponse.GetTAsync<List<DocumentDTO>>($"{endpoint}?{query}");

            var documents = new List<DocumentDTO>();

            // ✅ Xử lý response theo cấu trúc ResponseDTO từ API
            if (response != null && response.IsSuccess && response.Result != null)
            {
                documents = response.Result;

                // ✅ Filter documents theo Visibility
                documents = documents
                    .Where(doc =>
                        doc.Visibility == "Public" ||
                        doc.UserId == currentUserId
                    )
                    .ToList();
            }


            foreach (var doc in documents)
                try
                {
                    // Set ownership permissions
                    doc.CanEdit = doc.UserId == currentUserId;
                    doc.CanDelete = doc.UserId == currentUserId;

                    // Lấy thông tin rating cho document
                    var ratingResponse = await _apiResponse.GetTAsync<DocumentAverageRatingDTO>(
                        $"api/DocumentRating/document/{doc.DocumentId}");
                    if (ratingResponse?.Result != null)
                    {
                        doc.AverageRating = ratingResponse.Result.AverageRating;
                        doc.Ratings = ratingResponse.Result.Ratings ?? new List<DocumentRatingDTO>();
                    }
                    else
                    {
                        doc.AverageRating = null;
                        doc.Ratings = new List<DocumentRatingDTO>();
                    }

                    // Get user rating nếu có
                    if (currentUserId > 0)
                    {
                        var userRating = doc.Ratings?.FirstOrDefault(r => r.UserId == currentUserId);
                        doc.UserRating = userRating?.Rating;
                    }
                }
                catch (Exception docEx)
                {
                    _logger.LogWarning(docEx, "Error processing document {DocumentId}", doc.DocumentId);
                }

            _logger.LogInformation("Search successful with {Count} documents", documents.Count);
            return View("IndexUser", documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during search with SearchTerm: {SearchTerm}, SubjectId: {SubjectId}",
                searchTerm, SubjectId);

            // Đảm bảo ViewBag được set ngay cả khi có lỗi
            var subjects = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");
            ViewBag.Subjects = subjects ?? new List<SubjectDTO>();
            ViewBag.SelectedSubjectId = SubjectId;
            ViewBag.SearchTerm = searchTerm;

            return View("IndexUser", new List<DocumentDTO>());
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Download(Guid id)
    {
        var userId = GetUserId();
        if (userId == 0)
            return Json(new { success = false, message = "Please login to perform this function" });
        try
        {
            // Step 1: Call API to increment download count first
            await _apiService.PutAsync($"api/Document/increment-download/{id}", null);

            // Step 2: Then send request to API to download document
            var response = await _apiService.GetAsync($"api/Document/download/{id}");
            if (response.IsSuccessStatusCode)
            {
                var stream = await response.Content.ReadAsStreamAsync();
                // Get filename from Content-Disposition header
                var contentDisposition = response.Content.Headers.ContentDisposition;
                var filename = contentDisposition?.FileName ?? $"document_{id}.pdf";
                // Remove quotes if present
                filename = filename.Trim('"');
                // Get content type
                var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
                // Return file to user
                return File(stream, contentType, filename);
            }

            // Handle error
            _logger.LogError($"API error: {response.StatusCode}");
            return Json(new { success = false, message = "An error occurred while downloading document" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading document");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetUserDocuments()
    {
        var userId = GetUserId();
        if (userId == 0)
            return Json(new { success = false, message = "Please login to perform this function" });

        try
        {
            var response = await _apiService.GetAsync("api/Document/user");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                var jsonResponse = JsonDocument.Parse(responseContent);
                var rootElement = jsonResponse.RootElement;

                if (rootElement.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    rootElement.TryGetProperty("data", out var dataElement))
                {
                    var documents =
                        JsonSerializer.Deserialize<List<DocumentViewModel>>(dataElement.GetRawText(), options);
                    return Json(new { success = true, documents });
                }
                else
                {
                    // Fallback if API doesn't return expected format
                    var documents = JsonSerializer.Deserialize<List<DocumentViewModel>>(responseContent, options);
                    return Json(new { success = true, documents });
                }
            }

            return Json(new { success = false, message = "An error occurred while getting document list" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document list");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetGroupDocuments(long groupId)
    {
        var userId = GetUserId();
        if (userId == 0)
            return Json(new { success = false, message = "Please login to perform this function" });

        try
        {
            var response = await _apiService.GetAsync($"api/Document/group/{groupId}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                var jsonResponse = JsonDocument.Parse(responseContent);
                var rootElement = jsonResponse.RootElement;

                if (rootElement.TryGetProperty("success", out var successElement) &&
                    successElement.GetBoolean() &&
                    rootElement.TryGetProperty("data", out var dataElement))
                {
                    var documents =
                        JsonSerializer.Deserialize<List<DocumentViewModel>>(dataElement.GetRawText(), options);
                    return Json(new { success = true, documents });
                }
                else
                {
                    // Fallback if API doesn't return expected format
                    var documents = JsonSerializer.Deserialize<List<DocumentViewModel>>(responseContent, options);
                    return Json(new { success = true, documents });
                }
            }

            return Json(new { success = false, message = "An error occurred while getting group document list" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting group document list");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    public async Task<IActionResult> ShareDocument(Guid documentId)
    {
        try
        {
            var response = await _apiResponse.PostAsync<string>($"api/post/share_document/{documentId}");
            if (response.IsSuccess)
            {
                _logger.LogInformation("Successfully shared document with ID {DocumentId}", documentId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Document has been shared successfully!";
                return RedirectToAction("IndexUser");
            }

            _logger.LogWarning("Failed to share document: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to share document.";
            return RedirectToAction("IndexUser");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sharing document with ID {DocumentId}", documentId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while sharing the document.";
            return RedirectToAction("IndexUser");
        }
    }

    public async Task<IActionResult> IndexAdmin(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "DocumentManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responseDocument = await _apiResponse.GetTAsync<List<DocumentDTO>>(
                $"api/Document/pagination?page={page}&limit={limit}");

            if (responseDocument == null || !responseDocument.IsSuccess || responseDocument.Result == null)
            {
                _logger.LogError("Failed to fetch documents: {Message}", responseDocument?.Message ?? "Unknown error.");
                return View(new DocumentViewIndexDTO { UserId = userId });
            }

            var pagination = responseDocument.Pagination;

            return View(new DocumentViewIndexDTO
            {
                UserId = userId,
                ListDocuments = responseDocument.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching documents: {Message}", e.Message);
            return View(new DocumentViewIndexDTO());
        }
    }

    [HttpGet]
    public async Task<IActionResult> CreateAdmin()
    {
        ViewBag.ActivePage = "CreateAdmin";
        var subjectList = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");

        var activeSubjects = subjectList.Where(s => !s.IsDeleted.Value).ToList();

        if (!activeSubjects.Any()) ViewBag.SubjectMessage = "No subjects available.";

        ViewBag.Subjects = activeSubjects;
        return View(new DocumentDTO());
    }

    [HttpPost]
    public async Task<IActionResult> CreateAdmin(DocumentDTO documentDTO, IFormFile file)
    {
        try
        {
            ViewBag.ActivePage = "CreateAdmin";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogError("User authentication failed. Unable to retrieve UserId.");
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "User not authenticated.";
                return RedirectToAction("IndexAdmin");
            }

            documentDTO.CreatedBy = userId;
            documentDTO.UserId = null;

            //documentDTO.UserId = Convert.ToInt32(userId);
            _logger.LogInformation("Document created by User ID: {UserId}", documentDTO.UserId);


            if (file != null && file.Length > 0)
            {
                documentDTO.FilePath = file.FileName;

                const long maxFileSize = 7 * 1024 * 1024; // 7MB in bytes

                if (file.Length > maxFileSize)
                {
                    TempData["Error"] = "true";
                    TempData["ErrorMessage"] =
                        $"File size too large! The file size is {file.Length / (1024.0 * 1024.0):F2} MB, which exceeds the 7 MB limit.";

                }

            }

            var response =
                await _apiResponse.PostTWithFileAsync<DocumentDTO, object>("api/document", documentDTO, file);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to create document: {Message}", response?.Message ?? "Unexpected error.");

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response?.Message ?? "Failed to create document.";

                return RedirectToAction("IndexAdmin"); // vẫn giữ nguyên flow nếu lỗi, không chuyển hướng
            }

            TempData["Success"] = "true";
            TempData["SuccessMessage"] = "Document created successfully!";
            //TempData["RedirectUrl"] = Url.Action("Index", "Document"); // Hoặc viết "/Admin/Staff"
            return RedirectToAction("IndexAdmin");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while creating a document");

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while creating the document.";

            return RedirectToAction("IndexAdmin", "Document");
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditAdmin(Guid id)
    {
        ViewBag.ActivePage = "DocumentManagement";
        // Get document by id
        var response = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");
        if (!response.IsSuccess || response.Result == null) return NotFound();

        // Get Subject list using GetListAsync
        var subjectList = await _apiResponse.GetListAsync<SubjectDTO>("api/subject");

        // Pass Subject list to ViewBag
        ViewBag.Subjects = subjectList.Where(s => !s.IsDeleted.Value).ToList();

        return View(response.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdmin(Guid id, DocumentDTO documentDto, IFormFile file)
    {
        try
        {
            ViewBag.ActivePage = "DocumentManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogError("User authentication failed. Unable to retrieve UserId.");
                return Unauthorized("User not authenticated.");
            }

            // Remove ModelState.IsValid check as it might be checking required file
            // Instead, manually check required fields
            if (string.IsNullOrWhiteSpace(documentDto.Title))
            {
                ModelState.AddModelError("Title", "Title cannot be empty");
                var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
                ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
                return View(documentDto);
            }

            // Get original data from API
            var originalResponse = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");
            if (!originalResponse.IsSuccess || originalResponse.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to load original document data.";
                return View(documentDto);
            }

            var original = originalResponse.Result;

            // Merge data: if user didn't edit then use original data
            var merged = new DocumentDTO
            {
                Title = !string.IsNullOrWhiteSpace(documentDto.Title) ? documentDto.Title : original.Title,
                Description = !string.IsNullOrWhiteSpace(documentDto.Description)
                    ? documentDto.Description
                    : original.Description,
                SubjectId = documentDto.SubjectId ?? original.SubjectId,
                Visibility = !string.IsNullOrWhiteSpace(documentDto.Visibility)
                    ? documentDto.Visibility
                    : original.Visibility,
                FilePath = original.FilePath, // giữ nguyên vì không được chỉnh
                FileType = original.FileType, // giữ nguyên vì không được chỉnh
                UpdatedBy = original.UpdatedBy, // Gán UserId hiện tại vào UpdatedBy
                CreatedBy = original.CreatedBy,
                DeletedBy = original.DeletedBy,
                DeletedByName = original.DeletedByName,
                IsDeleted = original.IsDeleted,
                Status = original.Status,
                UserId = original.UserId
            };

            _logger.LogInformation("Sending document update request: {DocumentId}", id);

            using var formData = new MultipartFormDataContent();

            formData.Add(new StringContent(merged.Title), "Title");
            if (!string.IsNullOrEmpty(merged.Description))
                formData.Add(new StringContent(merged.Description), "Description");
            if (merged.SubjectId.HasValue)
                formData.Add(new StringContent(merged.SubjectId.ToString()), "SubjectId");
            if (!string.IsNullOrEmpty(merged.Visibility))
                formData.Add(new StringContent(merged.Visibility), "Visibility");

            // Required fields
            formData.Add(new StringContent(merged.FilePath), "FilePath");
            formData.Add(new StringContent(merged.FileType), "FileType");

            formData.Add(new StringContent(userId.ToString()), "UpdatedBy");

            formData.Add(new StringContent(merged.CreatedBy.ToString()), "CreatedBy");


            if (merged.IsDeleted.HasValue)
                formData.Add(new StringContent(merged.IsDeleted.Value.ToString()), "IsDeleted");

            // Nếu có thêm trường Status, DeletedBy, DeletedByName mà backend cần => thêm tương tự
            if (!string.IsNullOrEmpty(merged.Status))
                formData.Add(new StringContent(merged.Status), "Status");
            if (merged.DeletedBy.HasValue)
                formData.Add(new StringContent(merged.DeletedBy.Value.ToString()), "DeletedBy");

            // Gửi file nếu có file mới
            if (file != null && file.Length > 0)
            {
                var fileContent = new StreamContent(file.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                formData.Add(fileContent, "file", file.FileName);
            }
            else
            {
                // Add empty file field to signal no new file
                // This helps backend API know we don't want to update file
                formData.Add(new StringContent(""), "noFileUpdate");
            }

            // Send update request
            var response =
                await _apiResponse.PutTAsync<MultipartFormDataContent, DocumentDTO>($"api/document/{id}", formData);

            if (response.IsSuccess)
            {
                _logger.LogInformation("Document update successful: {DocumentId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Document updated successfully.";
                return RedirectToAction("IndexAdmin", new { id });
            }

            {
                _logger.LogWarning("Document update failed: {Message}", response.Message);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response.Message ?? "Unable to update document.";


                var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
                ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
                return View(documentDto);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating document: {DocumentId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";


            var subjectsResponse = await _apiResponse.GetTAsync<List<SubjectDTO>>("api/subject");
            ViewBag.Subjects = subjectsResponse.IsSuccess ? subjectsResponse.Result : new List<SubjectDTO>();
            return View(documentDto);
        }
    }

    public async Task<IActionResult> DetailAdmin(Guid id)
    {
        try
        {
            ViewBag.ActivePage = "DocumentManagement";
            var response = await _apiResponse.GetTAsync<DocumentDTO>($"api/document/{id}");

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to fetch document details: {Message}",
                    response.Message ?? "An unexpected error occurred.");
                return RedirectToAction("IndexAdmin", "Document");
            }

            return View(response.Result);
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching document details: {Message}", e.Message);
            return RedirectToAction("IndexAdmin", "Document");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDocuments(Guid id)
    {
        try
        {
            ViewBag.ActivePage = "DocumentManagement";
            if (id == Guid.Empty)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid document ID.";
                return RedirectToAction("IndexAdmin");
            }

            var userId = GetUserId();
            if (userId == 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please login to perform this function.";
                return RedirectToAction("Login", "Auth");
            }

            var url = $"api/Document/{id}?userId={userId}";
            var result = await _apiService.DeleteJsonAsync<ResponseDTO<object>>(url);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Document deleted successfully!";
                return RedirectToAction("IndexAdmin", "Document");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "An error occurred while deleting the document.";
            return RedirectToAction("IndexAdmin", "Document");

            //return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = $"Unexpected error: {ex.Message}";
            return RedirectToAction("IndexAdmin");
        }
    }

    public async Task<IActionResult> SearchDocuments(string keyword, string? visibility = null, string? status = null,
        bool? isDeleted = null)
    {
        try
        {
            ViewBag.ActivePage = "DocumentManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string from parameters
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword))
                queryParams.Add($"keyword={Uri.EscapeDataString(keyword)}");
            if (!string.IsNullOrWhiteSpace(visibility))
                queryParams.Add($"visibility={Uri.EscapeDataString(visibility)}");
            if (!string.IsNullOrWhiteSpace(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");
            if (isDeleted.HasValue)
                queryParams.Add($"isDeleted={isDeleted.Value.ToString().ToLower()}");

            var queryString = string.Join("&", queryParams);
            var apiUrl = $"api/Document/search?{queryString}";

            var response = await _apiResponse.GetTAsync<List<DocumentDTO>>(apiUrl);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Document not found: {Message}", response?.Message ?? "Unknown error.");
                return View("IndexAdmin", new DocumentViewIndexDTO { UserId = userId });
            }

            return View("IndexAdmin", new DocumentViewIndexDTO
            {
                UserId = userId,
                ListDocuments = response.Result,
                Pagination = null // Since search API doesn't have pagination
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("Error searching documents: {Message}", ex.Message);
            return View("IndexAdmin", new DocumentViewIndexDTO());
        }
    }
    //[HttpPost]
    //[ValidateAntiForgeryToken]
    //public async Task<IActionResult> ReportDocument(ReportViewModel model)
    //{
    //    try
    //    {
    //        _logger.LogInformation("Received document report request: {TargetType} {TargetId}, Reason length: {ReasonLength}",
    //            model.TargetType, model.TargetId, model.Reason?.Length ?? 0);

    //        var userId = GetUserId();
    //        if (userId == 0)
    //        {
    //            _logger.LogWarning("User not authenticated when trying to submit document report");

    //            TempData["Error"] = "true";
    //            TempData["ErrorMessage"] = "Please log in to report content.";
    //            return RedirectToAction("IndexUser"); // hoặc IndexDocument nếu muốn quay lại danh sách tài liệu
    //        }

    //        if (string.IsNullOrWhiteSpace(model.Reason) || model.Reason.Length < 10)
    //        {
    //            _logger.LogWarning("Report reason too short: {Length} characters", model.Reason?.Length ?? 0);

    //            TempData["Error"] = "true";
    //            TempData["ErrorMessage"] = "Please provide a detailed reason for your report (at least 10 characters).";
    //            return RedirectToAction("IndexUser");
    //        }

    //        var reportDto = new CreateReportDTO
    //        {
    //            TargetType = model.TargetType,
    //            DocumentId = model.DocumentId,
    //            TargetId = model.TargetId,
    //            Reason = model.Reason,
    //            GroupId = model.GroupId
    //        };

    //        _logger.LogInformation("Sending document report to API: {TargetType} {TargetId}", model.TargetType, model.TargetId);

    //        var response = await _apiResponse.PostTAsync<CreateReportDTO, ReportBasicInfo>("api/Report", reportDto);

    //        if (response == null || !response.IsSuccess)
    //        {
    //            _logger.LogError("Failed to submit document report: {Message}", response?.Message ?? "Unexpected error.");

    //            TempData["Error"] = "true";
    //            TempData["ErrorMessage"] = response?.Message ?? "Failed to submit report. Please try again later.";
    //            return RedirectToAction("IndexUser");
    //        }

    //        _logger.LogInformation("Successfully submitted document report: ReportId={ReportId}", response.Result.ReportId);

    //        TempData["Success"] = "true";
    //        TempData["SuccessMessage"] = response.Message ?? "Report submitted successfully!";
    //        // TempData["RedirectUrl"] = Url.Action("IndexUser", "Document"); // Nếu muốn redirect thêm

    //        return RedirectToAction("IndexUser");
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "Error submitting document report for {TargetType} {TargetId}",
    //            model.TargetType, model.TargetId);

    //        TempData["Error"] = "true";
    //        TempData["ErrorMessage"] = $"An unexpected error occurred: {ex.Message}";
    //        return RedirectToAction("IndexUser");
    //    }
    //}

}