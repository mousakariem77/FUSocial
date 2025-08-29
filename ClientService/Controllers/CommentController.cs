using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class CommentController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ApiService _apiService;
    private readonly ILogger<CommentController> _logger;
    private readonly TokenHelper _tokenHelper;

    public CommentController(
        ApiService apiService,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<CommentController> logger)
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
    public async Task<IActionResult> AddComment([FromBody] CreateCommentViewModel model)
    {
        _logger.LogInformation(
            "Starting add comment: PostId={PostId}, Content={Content}, ParentCommentId={ParentCommentId}, MentionCount={MentionCount}",
            model.PostId, model.Content, model.ParentCommentId, model.MentionedUsers?.Count ?? 0);

        var userId = GetUserId();
        if (!userId.HasValue)
        {
            _logger.LogWarning("Add comment failed: User not authenticated");
            return Json(new { success = false, message = "Please log in to perform this action" });
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            _logger.LogWarning("Add comment failed: Invalid data - {Errors}", string.Join(", ", errors));
            return Json(new
            {
                success = false,
                message = "Invalid data",
                errors
            });
        }

        try
        {
            var commentDto = new CreateCommentDTO
            {
                PostId = model.PostId,
                Content = model.Content, // Content already contains **UserName** from frontend
                ParentCommentId = model.ParentCommentId,
                MentionedUsers = model.MentionedUsers // Only for logging, not stored in DB
            };

            var endpoint = "api/Comment";
            _logger.LogInformation(
                "Sending request to API: {Endpoint} with ParentCommentId: {ParentId}, Mentions: [{Mentions}]",
                endpoint,
                model.ParentCommentId,
                model.MentionedUsers != null
                    ? string.Join(", ", model.MentionedUsers.Select(u => u.FullName))
                    : "None");

            var response = await _apiResponse.PostTAsync<CreateCommentDTO, CommentBasicInfo>(endpoint, commentDto);

            _logger.LogInformation("API response - Success: {Success}, Message: {Message}",
                response.IsSuccess, response.Message);

            if (response.IsSuccess && response.Result != null)
            {
                var isReply = model.ParentCommentId.HasValue;
                var actionType = isReply ? "reply" : "comment";

                return Json(new
                {
                    success = true,
                    message = response.Message ?? $"{actionType} added successfully",
                    comment = response.Result,
                    isReply,
                    parentCommentId = model.ParentCommentId,
                    mentionCount = model.MentionedUsers?.Count ?? 0
                });
            }

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error occurred while adding comment"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding comment with mentions");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    // ENHANCED: Process comments for hierarchical display with unlimited nesting
    private List<object> ProcessCommentsForDisplay(List<CommentBasicInfo> comments)
    {
        var result = new List<object>();

        // Group comments by parent
        var rootComments = comments.Where(c => !c.ParentCommentId.HasValue).ToList();
        var allReplies = comments.Where(c => c.ParentCommentId.HasValue).ToList();

        foreach (var rootComment in rootComments.OrderByDescending(c => c.CreatedAt))
        {
            var commentObj = BuildCommentObject(rootComment, allReplies);
            result.Add(commentObj);
        }

        return result;
    }

    // NEW: Build comment object with recursive reply structure
    private object BuildCommentObject(CommentBasicInfo comment, List<CommentBasicInfo> allReplies)
    {
        // Find direct replies to this comment
        var directReplies = allReplies
            .Where(r => r.ParentCommentId == comment.CommentId)
            .OrderBy(r => r.CreatedAt)
            .ToList();

        var replies = new List<object>();

        // Recursively build nested replies
        foreach (var reply in directReplies)
        {
            var replyObj = BuildCommentObject(reply, allReplies);
            replies.Add(replyObj);
        }

        return new
        {
            commentId = comment.CommentId,
            content = comment.Content,
            userId = comment.UserId,
            userFullName = comment.UserFullName,
            userProfilePicture = comment.UserProfilePicture,
            createdAt = comment.CreatedAt,
            isOwner = comment.IsOwner,
            likeCount = comment.LikeCount,
            isLikedByCurrentUser = comment.IsLikedByCurrentUser,
            isReply = comment.ParentCommentId.HasValue,
            parentCommentId = comment.ParentCommentId,
            parentCommentUserName = comment.ParentCommentUserName,
            replies,
            replyCount = replies.Count,
            totalNestedReplies = CountAllNestedReplies(replies)
        };
    }

    // NEW: Count all nested replies recursively
    private int CountAllNestedReplies(List<object> replies)
    {
        var count = replies.Count;

        foreach (dynamic reply in replies)
            if (reply.replies != null)
                count += CountAllNestedReplies((List<object>)reply.replies);

        return count;
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(long id)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var response = await _apiResponse.DeleteTAsync<object>($"api/Comment/{id}");

            if (response.IsSuccess)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Comment deleted successfully"
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error occurred while deleting comment"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting comment");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpPut]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateComment([FromBody] UpdateCommentViewModel model)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        if (!ModelState.IsValid)
            return Json(new
            {
                success = false,
                message = "Invalid data",
                errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
            });

        try
        {
            var commentDto = new UpdateCommentDTO
            {
                Content = model.Content
            };

            var response =
                await _apiResponse.PutTAsync<UpdateCommentDTO, CommentBasicInfo>($"api/Comment/{model.CommentId}",
                    commentDto);

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Comment updated successfully",
                    comment = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error occurred while updating comment"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating comment");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetComments(long postId, int page = 1, int pageSize = 20,
        bool includeReplies = true, bool loadAllNested = true)
    {
        try
        {
            var currentUserId = GetUserId();
            if (!currentUserId.HasValue)
                return Json(new { success = false, message = "Please log in to view comments" });

            // UPDATED: Use new nested comments endpoint
            var endpoint =
                $"api/Comment/post/{postId}/nested?page={page}&pageSize={pageSize}&includeReplies={includeReplies}&loadAllNested={loadAllNested}";

            _logger.LogInformation("Fetching nested comments from: {Endpoint}", endpoint);

            var response = await _apiResponse.GetTAsync<NestedCommentsResponse>(endpoint);

            if (response.IsSuccess && response.Result != null)
            {
                var nestedComments = response.Result;

                _logger.LogInformation("Successfully retrieved {Count} nested comments for post {PostId}",
                    nestedComments.Comments.Count, postId);

                return Json(new
                {
                    success = true,
                    comments = nestedComments.Comments,
                    totalCount = nestedComments.TotalCount,
                    page = nestedComments.Page,
                    pageSize = nestedComments.PageSize,
                    hasMorePages = nestedComments.Comments.Count == pageSize
                });
            }

            // FALLBACK: Use old endpoint if new one fails
            _logger.LogWarning("New nested endpoint failed, falling back to old endpoint");
            return await GetCommentsOldMethod(postId, page, pageSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting nested comments for post: {PostId}", postId);

            // FALLBACK: Try old method
            try
            {
                return await GetCommentsOldMethod(postId, page, pageSize);
            }
            catch (Exception fallbackEx)
            {
                _logger.LogError(fallbackEx, "Fallback method also failed for post: {PostId}", postId);
                return Json(new { success = false, message = $"Error occurred while loading comments: {ex.Message}" });
            }
        }
    }

    private async Task<IActionResult> GetCommentsOldMethod(long postId, int page, int pageSize)
    {
        var response = await _apiResponse.GetTAsync<List<CommentBasicInfo>>(
            $"api/Comment/post/{postId}?page={page}&pageSize={pageSize * 3}");

        if (response.IsSuccess && response.Result != null)
        {
            var comments = response.Result;
            var processedComments = ProcessCommentsForDisplay(comments);
            var paginatedComments = processedComments.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return Json(new
            {
                success = true,
                comments = paginatedComments,
                totalComments = comments.Count,
                totalRootComments = processedComments.Count,
                hasMorePages = processedComments.Count > page * pageSize
            });
        }

        return Json(new
        {
            success = false,
            message = response.Message ?? "Failed to load comments"
        });
    }

    // ENHANCED: Get replies with nested structure
    [HttpGet]
    public async Task<IActionResult> GetReplies(long commentId, int page = 1, int pageSize = 10)
    {
        try
        {
            var currentUserId = GetUserId();
            if (!currentUserId.HasValue)
                return Json(new { success = false, message = "Please log in to view replies" });

            var response = await _apiResponse.GetTAsync<List<CommentBasicInfo>>(
                $"api/Comment/{commentId}/replies?page={page}&pageSize={pageSize}");

            if (response.IsSuccess && response.Result != null)
            {
                var replies = response.Result;

                // Process replies to build nested structure
                var processedReplies = ProcessRepliesForDisplay(replies);

                _logger.LogInformation("Successfully retrieved {Count} replies for comment {CommentId}",
                    replies.Count, commentId);

                return Json(new
                {
                    success = true,
                    replies = processedReplies,
                    totalReplies = replies.Count,
                    hasMore = replies.Count == pageSize
                });
            }

            return Json(new
            {
                success = false,
                message = response.Message ?? "Failed to load replies"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting replies for comment: {CommentId}", commentId);
            return Json(new { success = false, message = $"Error occurred while loading replies: {ex.Message}" });
        }
    }

    // NEW: Process replies for display with nesting
    private List<object> ProcessRepliesForDisplay(List<CommentBasicInfo> replies)
    {
        var result = new List<object>();

        // Find root level replies (direct replies to the parent comment)
        var rootReplies = replies.Where(r => !HasParentInCurrentSet(r, replies)).ToList();

        foreach (var reply in rootReplies.OrderBy(r => r.CreatedAt))
        {
            var replyObj = BuildCommentObject(reply, replies);
            result.Add(replyObj);
        }

        return result;
    }

    // NEW: Check if a reply has a parent in the current reply set
    private bool HasParentInCurrentSet(CommentBasicInfo reply, List<CommentBasicInfo> allReplies)
    {
        if (!reply.ParentCommentId.HasValue) return false;

        return allReplies.Any(r => r.CommentId == reply.ParentCommentId.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LikeComment(long id)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var response =
                await _apiResponse.PostTAsync<object, LikeCommentResponse>($"api/Comment/like/{id}", new { });

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = "Like toggled successfully",
                    likeCount = response.Result.LikeCount,
                    isLiked = response.Result.IsLiked,
                    // ✅ Đảm bảo response có đầy đủ thông tin
                    commentId = id
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "Error occurred while liking comment"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error liking comment");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "CommentManagement";
            var response =
                await _apiResponse.PutAsync<object>($"api/Comment/delete_status?commentId={id}&isDeleted=true");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted comment with ID: {CommentId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Comment has been deleted successfully!";

                var previousUrl = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(previousUrl))
                    try
                    {
                        if (Uri.TryCreate(previousUrl, UriKind.Absolute, out var uri))
                        {
                            var relativePath = uri.PathAndQuery;
                            if (Url.IsLocalUrl(relativePath))
                                return Redirect(relativePath);
                        }

                        if (Url.IsLocalUrl(previousUrl))
                            return Redirect(previousUrl);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing previous URL: {PreviousUrl}", previousUrl);
                    }

                return RedirectToAction("IndexAdmin");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to delete comment.";
            return RedirectToAction("DetailAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting comment with ID: {CommentId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("DetailAdmin", new { id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> DetailAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "CommentManagement";
            var response = await _apiResponse.GetTAsync<CommentBasicInfo>($"api/Comment/{id}");


            // Kiểm tra null trước
            if (response == null)
            {
                _logger.LogWarning("Response is null for comment ID: {CommentId}", id);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Service not available.";
                return RedirectToAction("Comments", "Admin");
            }

            // Logic ĐÚNG
            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully retrieved comment details with ID: {CommentId}", id);
                return View(response.Result);
            }

            // Khi FAIL
            _logger.LogWarning("Comment not found with ID: {CommentId}. Message: {Message}", id, response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Comment not found.";
            return RedirectToAction("Comments", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving comment details with ID: {CommentId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while retrieving comment details.";
            return RedirectToAction("Comments", "Admin");
        }
    }


    [HttpGet]
    public async Task<IActionResult> EditAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "CommentManagement";
            var response = await _apiResponse.GetTAsync<CommentBasicInfo>($"api/Comment/{id}");

            if (response.IsSuccess && response.Result != null) return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Comment not found.";
            return RedirectToAction("Comments", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading edit form for user ID: {UserId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("Comments", "Admin");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdmin(CommentBasicInfo model)
    {
        _logger.LogInformation("EditAdmin method called with CommentId: {CommentId}, IsDeleted: {IsDeleted}",
            model.CommentId, model.IsDeleted);
        try
        {
            ViewBag.ActivePage = "CommentManagement";

            if (model.CommentId <= 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid Comment ID.";
                return View(model);
            }

            var dto = new EditAdminCommentDTO
            {
                CommentId = model.CommentId,
                IsDeleted = model.IsDeleted
            };

            var response = await _apiResponse.PutTAsync<EditAdminCommentDTO, object>(
                $"api/Comment/admin/{model.CommentId}", dto
            );

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully updated comment status for ID: {CommentId}", model.CommentId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Comment status has been updated successfully!";

                // Redirect thay vì return View
                return RedirectToAction("Comments", "Admin");
            }

            _logger.LogWarning("API returned failure: {Message}", response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update comment status.";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating comment status for ID: {CommentId}", model.CommentId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return View(model);
        }
    }
}