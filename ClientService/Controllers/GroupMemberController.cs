using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class GroupMemberController : BaseController
{
    public GroupMemberController(
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
    }

    private string GetReturnUrl()
    {
        // Check if there's a return URL in the request
        var returnUrl = Request.Query["returnUrl"].FirstOrDefault();
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return returnUrl;

        // Check the referer
        var referer = Request.Headers["Referer"].ToString();
        if (!string.IsNullOrEmpty(referer) && referer.Contains(Request.Host.Value))
            try
            {
                var uri = new Uri(referer);
                var relativePath = uri.PathAndQuery;
                if (Url.IsLocalUrl(relativePath)) return relativePath;
            }
            catch
            {
                // Ignore URL parsing errors
            }

        // Default fallback
        return "/Group/IndexUser";
    }

    public async Task<IActionResult> JoinGroup(int id)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User not authenticated for join group");
                var returnUrl = GetReturnUrl();
                return RedirectToAction("Login", "Auth", new { returnUrl });
            }

            // Store the current page for redirect
            var redirectUrl = GetReturnUrl();

            // Get group details to check privacy level
            var groupResponse = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");
            if (groupResponse == null || !groupResponse.IsSuccess || groupResponse.Result == null)
            {
                _logger.LogError("Failed to get group details for ID: {GroupId}", id);
                return Redirect(redirectUrl + "?error=" + Uri.EscapeDataString("Group not found."));
            }

            var group = groupResponse.Result;
            var privacyLevel = group.PrivacyLevel?.ToLower();

            // Check for existing membership first
            var existingMemberResponse =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{id}");
            if (existingMemberResponse.IsSuccess && existingMemberResponse.Result != null)
            {
                var isAlreadyMember = existingMemberResponse.Result.Any(m => m.UserId == userId);
                if (isAlreadyMember)
                    return Redirect(redirectUrl + "?info=" +
                                    Uri.EscapeDataString("You are already a member of this group."));
            }

            // Check if user already has a pending request for secret/private groups
            if (privacyLevel == "secret" || privacyLevel == "private")
            {
                var existingRequestResponse =
                    await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/pending/{id}");
                if (existingRequestResponse.IsSuccess && existingRequestResponse.Result != null)
                {
                    var userHasPendingRequest = existingRequestResponse.Result.Any(r => r.UserId == userId);
                    if (userHasPendingRequest)
                    {
                        var pendingMessage = privacyLevel == "secret"
                            ? "You already have a pending request for this secret group. Please wait for admin approval. ⏳"
                            : "You already have a pending request for this private group. Please wait for admin approval. ⏳";

                        return Redirect(redirectUrl + "?info=" + Uri.EscapeDataString(pendingMessage));
                    }
                }
            }

            var groupMember = new GroupMemberDTO
            {
                GroupId = id,
                UserId = userId
            };

            Console.WriteLine(
                $"Joining group with ID: {id} for user ID: {groupMember.UserId}, Privacy: {privacyLevel}");

            // Send privacy level to API so it can determine status
            var endpoint = $"api/GroupMember/create?privacyLevel={privacyLevel}";
            var response = await _apiResponse.PostTAsync<GroupMemberDTO, GroupMemberDTO>(endpoint, groupMember);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to join group {GroupId}: {Message}", id,
                    response?.Message ?? "Unknown error.");
                return Redirect(redirectUrl + "?error=" +
                                Uri.EscapeDataString(response?.Message ?? "Could not join group."));
            }

            // Success - different messages based on privacy level
            string successMessage;
            if (privacyLevel == "secret")
                successMessage =
                    "🔐 Your join request has been sent to the group admins. You'll be notified once approved.";
            else if (privacyLevel == "private")
                successMessage = "🔒 Your join request has been sent. Please wait for admin approval.";
            else
                successMessage = "🎉 Welcome! You have successfully joined the group.";

            return Redirect(redirectUrl + "?success=" + Uri.EscapeDataString(successMessage));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while joining the group {GroupId}.", id);
            var redirectUrl = GetReturnUrl();
            return Redirect(redirectUrl + "?error=" +
                            Uri.EscapeDataString("An unexpected error occurred while joining the group."));
        }
    }

    public async Task<IActionResult> LeaveGroup(int id)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User not authenticated for leave group");
                var returnUrl = GetReturnUrl();
                return RedirectToAction("Login", "Auth", new { returnUrl });
            }

            // Store the current page for redirect
            var redirectUrl = GetReturnUrl();

            // Use query parameters instead of body for DELETE request
            var endpoint = $"api/GroupMember/delete?groupId={id}&userId={userId}";
            var response = await _apiResponse.DeleteTAsync<string>(endpoint);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to leave group {GroupId}: {Message}", id,
                    response?.Message ?? "Unknown error.");
                return Redirect(redirectUrl + "?error=" +
                                Uri.EscapeDataString(response?.Message ?? "Could not leave group."));
            }

            return Redirect(
                redirectUrl + "?success=" + Uri.EscapeDataString("👋 You have successfully left the group."));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while leaving group {GroupId}.", id);
            var redirectUrl = GetReturnUrl();
            return Redirect(redirectUrl + "?error=" +
                            Uri.EscapeDataString("An unexpected error occurred while leaving the group."));
        }
    }

    public async Task<IActionResult> CancelRequest(int id)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User not authenticated for cancel request");
                var returnUrl = GetReturnUrl();
                return RedirectToAction("Login", "Auth", new { returnUrl });
            }

            // Store the current page for redirect
            var redirectUrl = GetReturnUrl();

            // First, get group information for better user feedback
            var groupResponse = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");
            var groupName = groupResponse?.Result?.Name ?? "the group";

            // Check if user actually has a pending request
            var pendingRequestResponse =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/pending/{id}");
            if (pendingRequestResponse.IsSuccess && pendingRequestResponse.Result != null)
            {
                var userHasPendingRequest = pendingRequestResponse.Result.Any(r => r.UserId == userId);
                if (!userHasPendingRequest)
                    return Redirect(redirectUrl + "?info=" +
                                    Uri.EscapeDataString($"You don't have any pending request for {groupName}."));
            }
            else
            {
                return Redirect(redirectUrl + "?error=" +
                                Uri.EscapeDataString("Unable to verify your request status."));
            }

            _logger.LogInformation("Canceling join request for user {UserId} from group {GroupId}", userId, id);

            // Cancel the request using the same delete endpoint (since pending requests are still GroupMember records)
            var endpoint = $"api/GroupMember/delete?groupId={id}&userId={userId}";
            var response = await _apiResponse.DeleteTAsync<string>(endpoint);

            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to cancel request for group {GroupId}: {Message}", id,
                    response?.Message ?? "Unknown error.");
                return Redirect(redirectUrl + "?error=" +
                                Uri.EscapeDataString(response?.Message ?? "Could not cancel your request."));
            }

            _logger.LogInformation("Successfully canceled join request for user {UserId} from group {GroupId}", userId,
                id);
            return Redirect(redirectUrl + "?success=" +
                            Uri.EscapeDataString(
                                $"✅ Your join request for {groupName} has been cancelled successfully."));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while canceling request for group {GroupId}.", id);
            var redirectUrl = GetReturnUrl();
            return Redirect(redirectUrl + "?error=" +
                            Uri.EscapeDataString("An unexpected error occurred while canceling your request."));
        }
    }
}