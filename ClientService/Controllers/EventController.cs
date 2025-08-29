using System.Net.Http.Headers;
using System.Text.Json;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class EventController : BaseController
{
    private readonly ApiService _responseDto;

    public EventController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<EventController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _responseDto = apiService;
    }

    public async Task<IActionResult> IndexUser(string searchTerm, string campus, string eventType)
    {
        try
        {
            var response = await _apiResponse.GetTAsync<List<EventDTO>>("api/Event/user/all");

            if (response.IsSuccess)
            {
                var events = response.Result;

                // Apply search filter
                if (!string.IsNullOrEmpty(searchTerm))
                    events = events.Where(e =>
                        e.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        e.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        e.Location.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    ).ToList();

                // Apply campus filter
                if (!string.IsNullOrEmpty(campus) && campus != "all")
                    events = events.Where(e =>
                        e.Location.Contains(campus, StringComparison.OrdinalIgnoreCase)
                    ).ToList();

                if (!string.IsNullOrEmpty(eventType) && eventType != "all")
                    events = events.Where(e =>
                        e.Type.Contains(eventType, StringComparison.OrdinalIgnoreCase)
                    ).ToList();

                // Pass filter values to view
                ViewData["searchTerm"] = searchTerm;
                ViewBag.SelectedCampus = campus;
                ViewBag.SelectedEventType = eventType;

                return View(events);
            }

            _logger.LogWarning("Failed to fetch events from API: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load event list.";
            return View(new List<EventDTO>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching events for user dashboard");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while loading the event list.";
            return View(new List<EventDTO>());
        }
    }

    public async Task<IActionResult> IndexAdmin()
    {
        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.GetTAsync<List<EventDTO>>("api/Event");

            if (response.IsSuccess)
            {
                // Phân chia events theo status
                var viewModel = new AdminEventIndexViewModel
                {
                    PendingEvents = response.Result.Where(e => e.Status == "Pending").ToList(),
                    ApprovedEvents = response.Result.Where(e => e.Status == "Approved").ToList(),
                    RejectedEvents = response.Result.Where(e => e.Status == "Rejected").ToList()
                };

                return View(viewModel);
            }

            _logger.LogWarning("Failed to fetch events from API: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load event list.";
            return View(new AdminEventIndexViewModel());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching events for admin dashboard");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while loading the event list.";
            return View(new AdminEventIndexViewModel());
        }
    }

    // Fix ClientService EventController.cs - DetailsUser method
    public async Task<IActionResult> DetailsUser(int id)
    {
        var viewModel = new DetailsEventUserView();
        try
        {
            var responseEvent = await _apiResponse.GetTAsync<EventDTO>($"api/Event/{id}");
            if (responseEvent.IsSuccess)
            {
                viewModel.Event = responseEvent.Result;

                // FIX: Safer parsing of members response
                try
                {
                    var responseMembers = await _apiResponse.GetTAsync<object>($"api/Event/{id}/members");
                    if (responseMembers?.IsSuccess == true && responseMembers.Result != null)
                    {
                        // Parse using JsonElement to avoid dynamic binding issues
                        var jsonElement = (JsonElement)responseMembers.Result;

                        if (jsonElement.TryGetProperty("totalMembers", out var totalMembersElement))
                            viewModel.ParticipantCount = totalMembersElement.GetInt32();
                        else
                            viewModel.ParticipantCount = 0;

                        _logger.LogInformation("Loaded {Count} participants for event {EventId}",
                            viewModel.ParticipantCount, id);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to load participants for event {EventId}: {Message}",
                            id, responseMembers?.Message ?? "Unknown error");
                        viewModel.ParticipantCount = 0;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error parsing participants response for event {EventId}", id);
                    viewModel.ParticipantCount = 0;
                }

                // Load suggested events
                var responseEventList = await _apiResponse.GetTAsync<List<EventDTO>>("api/Event/user/all");
                if (responseEventList.IsSuccess)
                    viewModel.ListEvent = responseEventList.Result;
                else
                    viewModel.ListEvent = new List<EventDTO>();

                return View(viewModel);
            }

            _logger.LogWarning("Failed to retrieve event details for ID {EventId}: {Message}", id,
                responseEvent.Message);
            return RedirectToAction("NotFound", "Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching event details for ID {EventId}", id);
            return RedirectToAction("Error", "Error");
        }
    }

    public async Task<IActionResult> DetailsAdmin(int id)
    {
        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.GetTAsync<EventDTO>($"api/Event/{id}");
            if (response.IsSuccess)
            {
                // FIX: Safer participant count loading for approved events
                if (response.Result.Status == "Approved")
                    try
                    {
                        var membersResponse = await _apiResponse.GetTAsync<object>($"api/Event/{id}/members");
                        if (membersResponse?.IsSuccess == true && membersResponse.Result != null)
                        {
                            var jsonElement = (JsonElement)membersResponse.Result;

                            if (jsonElement.TryGetProperty("totalMembers", out var totalMembersElement))
                                response.Result.ParticipantCount = totalMembersElement.GetInt32();
                            else
                                response.Result.ParticipantCount = 0;

                            _logger.LogInformation("Loaded {Count} participants for admin view of event {EventId}",
                                response.Result.ParticipantCount, id);
                        }
                        else
                        {
                            response.Result.ParticipantCount = 0;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error loading participants for admin view of event {EventId}", id);
                        response.Result.ParticipantCount = 0;
                    }

                return View(response.Result);
            }

            _logger.LogWarning("Failed to retrieve event details for ID {EventId}: {Message}", id, response.Message);
            return RedirectToAction("NotFound", "Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching event details for ID {EventId}", id);
            return RedirectToAction("Error", "Error");
        }
    }

    // Update EditAdmin GET method
    public async Task<IActionResult> EditAdmin(int id)
    {
        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.GetTAsync<EventDTO>($"api/Event/{id}");
            if (response.IsSuccess) return View(response.Result);

            _logger.LogWarning("Failed to retrieve event Edit for ID {EventId}: {Message}", id, response.Message);
            return RedirectToAction("NotFound", "Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching event Edit for ID {EventId}", id);
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveEvent(int id)
    {
        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.PostTAsync<object, object>($"api/Event/approve/{id}", null);

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully approved event with ID {EventId}", id);

                // Clear any existing temp data first
                TempData.Clear();

                // Set success data with specific ActionType
                TempData["Success"] = "true";
                TempData["ActionType"] = "ApproveEvent";
                TempData["SuccessMessage"] = "Event has been approved successfully!";

                return RedirectToAction("DetailsAdmin", new { id });
            }

            _logger.LogWarning("Failed to approve event with ID {EventId}: {Message}", id, response?.Message);

            // Clear any existing temp data first
            TempData.Clear();

            TempData["Error"] = "true";
            TempData["ActionType"] = "ApproveEvent";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to approve event.";

            return RedirectToAction("DetailsAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while approving EventId: {EventId}", id);

            // Clear any existing temp data first
            TempData.Clear();

            TempData["Error"] = "true";
            TempData["ActionType"] = "ApproveEvent";
            TempData["ErrorMessage"] = "Unable to approve event due to an unexpected error.";

            return RedirectToAction("DetailsAdmin", new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectEvent(int id)
    {
        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.PostTAsync<object, object>($"api/Event/reject/{id}", null);

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully rejected event with ID {EventId}", id);

                // Clear any existing temp data first
                TempData.Clear();

                // Set success data with specific ActionType
                TempData["Success"] = "true";
                TempData["ActionType"] = "RejectEvent";
                TempData["SuccessMessage"] = "Event has been rejected successfully!";

                return RedirectToAction("DetailsAdmin", new { id });
            }

            _logger.LogWarning("Failed to reject event with ID {EventId}: {Message}", id, response?.Message);

            // Clear any existing temp data first
            TempData.Clear();

            TempData["Error"] = "true";
            TempData["ActionType"] = "RejectEvent";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to reject event.";

            return RedirectToAction("DetailsAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while rejecting EventId: {EventId}", id);

            // Clear any existing temp data first
            TempData.Clear();

            TempData["Error"] = "true";
            TempData["ActionType"] = "RejectEvent";
            TempData["ErrorMessage"] = "Unable to reject event due to an unexpected error.";

            return RedirectToAction("DetailsAdmin", new { id });
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditAdmin(EventDTO eventDto)
    {
        if (eventDto.EventId <= 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Invalid event ID.";
            return View(eventDto);
        }

        try
        {
            ViewBag.ActivePage = "EventManagement";
            var response = await _apiResponse.PutTAsync<EventDTO, EventDTO>($"api/Event/{eventDto.EventId}", eventDto);

            if (response?.IsSuccess == true)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = $"Event '{eventDto.Name}' has been updated successfully!";
                return View(response.Result ?? eventDto);
            }

            _logger.LogWarning("Failed to update EventId: {EventId}", eventDto.EventId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to update event. Please try again.";
            return View(eventDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating EventId: {EventId}", eventDto.EventId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            return View(eventDto);
        }
    }

    [HttpGet]
    public IActionResult CreateAdmin()
    {
        ViewBag.ActivePage = "CreateEvent";
        return View();
    }


    [HttpPost]
    public async Task<IActionResult> CreateAdmin(EventDTO eventDto)
    {
        try
        {
            ViewBag.ActivePage = "CreateEvent";
            var currentUserId = GetUserId(); // This gets Admin ID from token

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the information entered.";
                return View(eventDto);
            }

            if (string.IsNullOrWhiteSpace(eventDto.Name))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Event name is required.";
                return View(eventDto);
            }

            if (!eventDto.StartDate.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Start date is required.";
                return View(eventDto);
            }

            if (currentUserId <= 0)
            {
                _logger.LogError("Current admin ID is null, cannot create event");
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to identify current admin.";
                return View(eventDto);
            }

            // Handle default image if no file uploaded
            if (eventDto.File == null || eventDto.File.Length == 0)
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "avatar.jpg");

                if (System.IO.File.Exists(filePath))
                {
                    var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    eventDto.File = new FormFile(fileStream, 0, fileStream.Length, "file", "event.jpg")
                    {
                        Headers = new HeaderDictionary(),
                        ContentType = "image/jpg"
                    };
                }
                else
                {
                    _logger.LogError("Default event image not found at path: {FilePath}", filePath);
                    TempData["Error"] = "true";
                    TempData["ErrorMessage"] = "Default event image not found.";
                    return View(eventDto);
                }
            }

            // Build form data
            using var formData = new MultipartFormDataContent();

            // Basic event information
            formData.Add(new StringContent(eventDto.Name ?? string.Empty), "Name");
            formData.Add(new StringContent(eventDto.Type ?? string.Empty), "Type");
            formData.Add(new StringContent(eventDto.Description ?? string.Empty), "Description");
            formData.Add(new StringContent(eventDto.Location ?? string.Empty), "Location");
            formData.Add(new StringContent(eventDto.MediaUrl ?? string.Empty), "MediaUrl");

            if (eventDto.StartDate.HasValue)
            {
                var startDateStr = eventDto.StartDate.Value.ToString("yyyy-MM-ddTHH:mm:ss");
                formData.Add(new StringContent(startDateStr), "StartDate");
            }

            if (eventDto.EndDate.HasValue)
            {
                var endDateStr = eventDto.EndDate.Value.ToString("yyyy-MM-ddTHH:mm:ss");
                formData.Add(new StringContent(endDateStr), "EndDate");
            }

            var createAtStr = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            formData.Add(new StringContent(createAtStr), "CreateAt");

            // Admin created events are automatically approved
            formData.Add(new StringContent("Approved"), "Status");
            formData.Add(new StringContent("false"), "IsDelete");
            formData.Add(new StringContent("true"), "IsActive");

            var fileContent = new StreamContent(eventDto.File.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(eventDto.File.ContentType);
            formData.Add(fileContent, "File", eventDto.File.FileName);

            // Use admin-specific endpoint
            var response = await _apiResponse.PostMultipartAsync<object>("api/Event/admin/create", formData);

            if (response.IsSuccess)
            {
                _logger.LogInformation("Event '{EventName}' created successfully by admin {AdminId}",
                    eventDto.Name, currentUserId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Event has been created successfully!";
                return RedirectToAction("CreateAdmin");
            }

            _logger.LogWarning("Failed to create event '{EventName}': {Message}", eventDto.Name, response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Unable to create event.";
            return View(eventDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating event '{EventName}'", eventDto.Name ?? "Unknown");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while creating the event. Please try again.";
            return View(eventDto);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var response = await _apiResponse.DeleteTAsync<string>($"api/Event/{id}");
            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted event with ID {EventId}", id);
                TempData["Success"] = "true";
                var previousUrl = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(previousUrl))
                    try
                    {
                        if (Uri.TryCreate(previousUrl, UriKind.Absolute, out var uri))
                        {
                            var relativePath = uri.PathAndQuery;
                            if (Url.IsLocalUrl(relativePath)) return Redirect(relativePath);
                        }

                        if (Url.IsLocalUrl(previousUrl)) return Redirect(previousUrl);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing previous URL: {PreviousUrl}", previousUrl);
                    }

                return RedirectToAction("IndexAdmin");
            }

            _logger.LogWarning("Failed to delete event with ID {EventId}: {Message}", id, response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to delete event.";
            return RedirectToAction("DetailsAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting EventId: {EventId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to delete event.";
            return RedirectToAction("DetailsAdmin", new { id });
        }
    }

    // Rest of the existing methods remain the same...
    public IActionResult EventRegistration()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred in EventRegistration action");
            return View();
        }
    }

  [HttpPost]
public async Task<IActionResult> EventRegistration(EventProposalDTO proposalDto)
{
    try
    {
        var currentUserId = GetUserId();
        if (currentUserId == 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "You must be logged in to submit an event proposal.";
            return View(proposalDto);
        }

        // Enhanced validation
        if (!ModelState.IsValid)
        {
            // Get specific validation errors
            var errors = ModelState
                .Where(x => x.Value.Errors.Count > 0)
                .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                .ToList();

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please check the information entered: " + 
                string.Join(", ", errors.SelectMany(e => e.Errors));
            
            return View(proposalDto);
        }

        // Additional server-side validation
        if (string.IsNullOrWhiteSpace(proposalDto.Description) || proposalDto.Description.Trim().Length < 20)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Event description must be at least 20 characters long.";
            ModelState.AddModelError("Description", "Description must be at least 20 characters long");
            return View(proposalDto);
        }

        if (proposalDto.StartDate <= DateTime.Now)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Start date must be in the future.";
            ModelState.AddModelError("StartDate", "Start date must be in the future");
            return View(proposalDto);
        }

        if (proposalDto.EndDate <= proposalDto.StartDate)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "End date must be after start date.";
            ModelState.AddModelError("EndDate", "End date must be after start date");
            return View(proposalDto);
        }

        // Handle default image if no file uploaded
        if (proposalDto.File == null || proposalDto.File.Length == 0)
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "event-default.jpg");
            if (System.IO.File.Exists(filePath))
            {
                var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                proposalDto.File = new FormFile(fileStream, 0, fileStream.Length, "file", "event-default.jpg")
                {
                    Headers = new HeaderDictionary(),
                    ContentType = "image/jpg"
                };
            }
        }

        // Build form data for proposal
        using var formData = new MultipartFormDataContent();
        formData.Add(new StringContent(proposalDto.Name ?? string.Empty), "Name");
        formData.Add(new StringContent(proposalDto.Type ?? string.Empty), "Type");
        formData.Add(new StringContent(proposalDto.Description ?? string.Empty), "Description");
        formData.Add(new StringContent(proposalDto.Location ?? string.Empty), "Location");

        if (proposalDto.StartDate.HasValue)
            formData.Add(new StringContent(proposalDto.StartDate.Value.ToString("yyyy-MM-ddTHH:mm:ss")),
                "StartDate");

        if (proposalDto.EndDate.HasValue)
            formData.Add(new StringContent(proposalDto.EndDate.Value.ToString("yyyy-MM-ddTHH:mm:ss")), "EndDate");

        if (proposalDto.File != null)
        {
            var fileContent = new StreamContent(proposalDto.File.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(proposalDto.File.ContentType);
            formData.Add(fileContent, "File", proposalDto.File.FileName);
        }

        // Use regular proposal endpoint (for users)
        var response = await _apiResponse.PostMultipartAsync<object>("api/Event/proposal", formData);

        if (response.IsSuccess)
        {
            _logger.LogInformation("Event proposal '{EventName}' submitted successfully by user {UserId}",
                proposalDto.Name, currentUserId);
            TempData["Success"] = "true";
            TempData["SuccessMessage"] =
                "Your event proposal has been submitted successfully! It will be reviewed by the admin team.";

            // Clear the form
            ModelState.Clear();
            return View(new EventProposalDTO());
        }

        _logger.LogWarning("Failed to submit event proposal '{EventName}': {Message}",
            proposalDto.Name, response.Message);
        TempData["Error"] = "true";
        TempData["ErrorMessage"] = response.Message ?? "Unable to submit proposal.";
        return View(proposalDto);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error occurred while submitting event proposal '{EventName}'",
            proposalDto.Name ?? "Unknown");
        TempData["Error"] = "true";
        TempData["ErrorMessage"] = "An error occurred while submitting your proposal. Please try again.";
        return View(proposalDto);
    }
}
    [HttpGet]
    public async Task<IActionResult> GetEventMembers(long eventId)
    {
        try
        {
            _logger.LogInformation("Getting members for event {EventId}", eventId);

            var response = await _apiResponse.GetTAsync<object>($"api/Event/{eventId}/members");

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to get event members: {Message}", response?.Message ?? "Unknown error");
                return Json(new
                {
                    success = false,
                    message = response?.Message ?? "Failed to get event members",
                    result = new { TotalMembers = 0, Members = new List<object>() }
                });
            }

            _logger.LogInformation("Successfully retrieved event members for event {EventId}", eventId);

            // FIXED: Return the response directly since API already has correct structure
            return Json(new
            {
                success = true,
                message = "Event members retrieved successfully",
                result = response.Result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting event members for event {EventId}", eventId);
            return Json(new
            {
                success = false,
                message = "An error occurred while getting event members",
                result = new { TotalMembers = 0, Members = new List<object>() }
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> CheckRegistration(long eventId)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
                return Json(new
                {
                    success = false,
                    message = "User not authenticated",
                    isRegistered = false
                });

            _logger.LogInformation("Checking registration for user {UserId} and event {EventId}", userId, eventId);

            var response = await _apiResponse.GetTAsync<bool>($"api/Event/check-registration/{eventId}");

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to check registration: {Message}", response?.Message ?? "Unknown error");
                return Json(new
                {
                    success = false,
                    message = response?.Message ?? "Failed to check registration",
                    isRegistered = false
                });
            }

            return Json(new
            {
                success = true,
                message = "Registration status checked successfully",
                isRegistered = response.Result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking registration for event {EventId}", eventId);
            return Json(new
            {
                success = false,
                message = "An error occurred while checking registration",
                isRegistered = false
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> RegisterForEvent([FromBody] RegisterEventRequest request)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
                return Json(new
                {
                    success = false,
                    message = "User not authenticated"
                });

            _logger.LogInformation("User {UserId} registering for event {EventId}", userId, request.EventId);

            // Use regular register endpoint (for users)
            var response = await _apiResponse.PostTAsync<RegisterEventRequest, object>(
                "api/Event/register",
                request
            );

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to register for event: {Message}", response?.Message ?? "Unknown error");
                return Json(new
                {
                    success = false,
                    message = response?.Message ?? "Registration failed"
                });
            }

            return Json(new
            {
                success = true,
                message = "Successfully registered for event",
                result = response.Result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering for event {EventId}", request.EventId);
            return Json(new
            {
                success = false,
                message = "An error occurred during registration"
            });
        }
    }

    // NEW: My Events (for users to see their registered events)
    public async Task<IActionResult> MyEvents()
    {
        try
        {
            var currentUserId = GetUserId();
            if (currentUserId == 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You must be logged in to view your events.";
                return RedirectToAction("Login", "Auth");
            }

            var response = await _apiResponse.GetTAsync<List<EventMemberDTO>>($"api/User/{currentUserId}/events");

            if (response.IsSuccess) return View(response.Result);

            _logger.LogWarning("Failed to fetch user events: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load your events.";
            return View(new List<EventMemberDTO>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching user events");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while loading your events.";
            return View(new List<EventMemberDTO>());
        }
    }

    public async Task<IActionResult> ShareEvent(int eventId)
    {
        try
        {
            var response = await _apiResponse.PostAsync<string>($"api/post/share_event/{eventId}");
            if (response.IsSuccess)
            {
                _logger.LogInformation("Successfully shared event with ID {EventId}", eventId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Event has been shared successfully!";
                return RedirectToAction("IndexUser");
            }

            _logger.LogWarning("Failed to share event: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to share event.";
            return RedirectToAction("IndexUser");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sharing event with ID {EventId}", eventId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while sharing the event.";
            return RedirectToAction("IndexUser");
        }
    }
    public async Task<IActionResult> SearchEvent(string searchTerm, string campus, string eventType, string activeTab)
    {
        try
        {
            // Build query string
            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(searchTerm))
                queryParams.Add($"titleKeyword={Uri.EscapeDataString(searchTerm)}");
            if (!string.IsNullOrEmpty(eventType) && eventType != "all")
                queryParams.Add($"eventType={Uri.EscapeDataString(eventType)}");
            if (!string.IsNullOrEmpty(campus) && campus != "all")
                queryParams.Add($"location={Uri.EscapeDataString(campus)}");
            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API và nhận về List<EventDTO>
            var response = await _apiResponse.GetTAsync<List<EventDTO>>($"api/Event/search{queryString}");
            if (response.IsSuccess)
            {
                var events = response.Result ?? new List<EventDTO>();

                // Build ViewModel giống như IndexAdmin
                var model = new AdminEventIndexViewModel
                {
                    PendingEvents = events.Where(e => e.Status == "Pending").ToList(),
                    ApprovedEvents = events.Where(e => e.Status == "Approved").ToList(),
                    RejectedEvents = events.Where(e => e.Status == "Rejected").ToList(),
                    PendingPagination = new PaginationDTO { Page = 1, TotalPages = 1 },
                    ApprovedPagination = new PaginationDTO { Page = 1, TotalPages = 1 },
                    RejectedPagination = new PaginationDTO { Page = 1, TotalPages = 1 }
                };

                // Giữ lại filter trên UI
                ViewData["searchTerm"] = searchTerm;
                ViewBag.SelectedCampus = campus;
                ViewBag.SelectedEventType = eventType;

                // Truyền activeTab để JavaScript biết tab nào cần hiển thị
                ViewBag.ActiveTab = !string.IsNullOrEmpty(activeTab) ? activeTab : "approved";

                return View("IndexAdmin", model);
            }

            _logger.LogWarning("Failed to search events from API: {Message}", response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to search events.";
            return View("IndexAdmin", new AdminEventIndexViewModel());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching events from client");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while searching events.";
            return View("IndexAdmin", new AdminEventIndexViewModel());
        }
    }



}