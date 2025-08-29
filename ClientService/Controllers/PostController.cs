using System.Net.Http.Headers;
using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class PostController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<PostController> _logger;
    private readonly TokenHelper _tokenHelper;

    public PostController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<PostController> logger)
    {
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
    public async Task<IActionResult> Create([FromForm] CreatePostViewModel model)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
                return Json(new { success = false, message = "Please log in to perform this action" });

            _logger.LogInformation("Processing create post request");

            using var formData = new MultipartFormDataContent();

            formData.Add(new StringContent(model.Content ?? string.Empty), "Content");
            formData.Add(new StringContent(model.AccessModifier ?? "Public"), "AccessModifier");
            formData.Add(new StringContent(model.GroupId.HasValue ? model.GroupId.ToString() : "0"), "GroupId");

            if (model.Images != null && model.Images.Any())
            {
                _logger.LogInformation($"Processing {model.Images.Count} image files");

                foreach (var image in model.Images)
                    if (image != null && image.Length > 0)
                    {
                        var memoryStream = new MemoryStream();
                        await image.CopyToAsync(memoryStream);
                        memoryStream.Position = 0;

                        var fileContent = new StreamContent(memoryStream);
                        fileContent.Headers.ContentType = new MediaTypeHeaderValue(image.ContentType);

                        formData.Add(fileContent, "imageFiles", image.FileName);
                        _logger.LogInformation($"Added file: {image.FileName}, Size: {image.Length}");
                    }
            }

            _logger.LogInformation("Sending request to API using ApiResponse");

            var response = await _apiResponse.PostMultipartAsync<PostViewModel>("api/Post", formData);

            _logger.LogInformation($"API response - Success: {response.IsSuccess}, Message: {response.Message}");

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Post created successfully",
                    data = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while creating the post"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception in Create action");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpPut]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromBody] EditPostViewModel model)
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
            var editDto = new EditPostDTO
            {
                PostId = model.PostId,
                Content = model.Content,
                AccessModifier = model.AccessModifier,
                IsShare = model.IsShare
            };

            var response = await _apiResponse.PutTAsync<EditPostDTO, PostViewModel>("api/Post/edit", editDto);

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Post updated successfully",
                    data = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while updating the post"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating the post");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var response = await _apiResponse.DeleteTAsync<object>($"api/Post/{id}");

            if (response.IsSuccess)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Post deleted successfully"
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while deleting the post"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting the post");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Like(long id)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
                return Json(new { success = false, message = "Please log in to perform this action" });

            // Get post to check if it exists
            var post = await _apiResponse.GetTAsync<PostViewModel>($"api/Post/{id}");
            if (!post.IsSuccess || post.Result == null)
                return Json(new { success = false, message = "Post not found" });

            // Submit like request
            var response = await _apiResponse.PostTAsync<object, LikePostResponse>($"api/Post/like/{id}", new { });

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Like toggled successfully",
                    likeCount = response.Result.LikeCount
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while liking the post"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while liking post {PostId}", id);
            return Json(new
            {
                success = false,
                message = "An error occurred while processing your request"
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Share([FromBody] SharePostViewModel model)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var shareDto = new SharePostInputDTO
            {
                OriginalPostId = model.OriginalPostId,
                CustomContent = model.CustomContent,
                AccessModifier = model.AccessModifier
            };

            var response = await _apiResponse.PostTAsync<SharePostInputDTO, PostViewModel>("api/Post/share", shareDto);

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Post shared successfully",
                    post = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while sharing the post"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while sharing the post");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetPostDetails(long id)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var response = await _apiResponse.GetTAsync<PostViewModel>($"api/Post/{id}");

            if (response.IsSuccess && response.Result != null)
            {
                var post = response.Result;
                post.IsOwner = userId.Value == post.UserId;

                _logger.LogInformation(
                    "Post details - Post ID: {PostId}, Post User ID: {PostUserId}, Current User ID: {CurrentUserId}, Is Owner: {IsOwner}",
                    post.PostId, post.UserId, userId.Value, post.IsOwner);

                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Post retrieved successfully",
                    post
                });
            }

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while retrieving post details"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving post details");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetLikers(long id)
    {
        var userId = GetUserId();
        if (!userId.HasValue)
            return Json(new { success = false, message = "Please log in to perform this action" });

        try
        {
            var response = await _apiResponse.GetTAsync<List<UserBasicInfo>>($"api/Post/likers/{id}");

            if (response.IsSuccess && response.Result != null)
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Users retrieved successfully",
                    users = response.Result
                });

            return Json(new
            {
                success = false,
                message = response.Message ?? "An error occurred while retrieving the list of likers"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving the list of likers");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> DetailAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PostManagement";
            var response = await _apiResponse.GetTAsync<PostViewModel>($"api/Post/{id}");

            // Kiểm tra null trước
            if (response == null)
            {
                _logger.LogWarning("Response is null for post ID: {PostId}", id);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Service not available.";
                return RedirectToAction("Posts", "Admin");
            }

            // Logic ĐÚNG
            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully retrieved post details with ID: {PostId}", id);
                return View(response.Result);
            }

            // Khi FAIL
            _logger.LogWarning("Post not found with ID: {PostId}. Message: {Message}", id, response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Post not found.";
            return RedirectToAction("Posts", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving post details with ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while retrieving post details.";
            return RedirectToAction("Posts", "Admin");
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PostManagement";
            var response = await _apiResponse.GetTAsync<PostViewModel>($"api/Post/{id}");

            if (response.IsSuccess && response.Result != null) return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Post not found.";
            return RedirectToAction("Posts", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading edit form for user ID: {UserId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("Posts", "Admin");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdmin(PostViewModel model)
    {
        _logger.LogInformation("EditAdmin method called with PostId: {PostId}, IsDeleted: {IsDeleted}",
            model.PostId, model.IsDeleted);
        try
        {
            ViewBag.ActivePage = "PostManagement";

            if (model.PostId <= 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid Post ID.";
                return View(model);
            }

            var dto = new EditAdminPostDTO
            {
                PostId = model.PostId,
                IsDeleted = model.IsDeleted
            };

            var response = await _apiResponse.PutTAsync<EditAdminPostDTO, object>(
                $"api/Post/admin/{model.PostId}", dto
            );

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully updated post status for ID: {PostId}", model.PostId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Post status has been updated successfully!";

                // Redirect thay vì return View
                return RedirectToAction("Posts", "Admin");
            }

            _logger.LogWarning("API returned failure: {Message}", response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update post status.";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating post status for ID: {PostId}", model.PostId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PostManagement";
            var response = await _apiResponse.PutAsync<object>($"api/Post/delete_status?postId={id}&isDeleted=true");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted post with ID: {PostId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Post has been deleted successfully!";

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
            TempData["ErrorMessage"] = response?.Message ?? "Failed to delete post.";
            return RedirectToAction("DetailAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting post with ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("DetailAdmin", new { id });
        }
    }
}