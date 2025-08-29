using APIService.DTO;
using APIService.Services;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportController : ControllerBase
{
    private readonly ICommentService _commentService;
    private readonly IDocumentService _documentService;
    private readonly IGroupMemberService _groupMemberService;
    private readonly IGroupService _groupService;
    private readonly ILogger<ReportController> _logger;
    private readonly IPostService _postService;
    private readonly IReportService _reportService;
    private readonly TokenService _tokenService;
    private readonly IUserService _userService;

    public ReportController(
        IReportService reportService,
        IUserService userService,
        IGroupService groupService,
        IGroupMemberService groupMemberService,
        IPostService postService,
        ICommentService commentService,
        TokenService tokenService,
        ILogger<ReportController> logger,
        IDocumentService documentService
    )
    {
        _reportService = reportService;
        _userService = userService;
        _groupService = groupService;
        _groupMemberService = groupMemberService;
        _postService = postService;
        _commentService = commentService;
        _tokenService = tokenService;
        _documentService = documentService;
        _logger = logger;
    }

    // Helper method to get current user ID from token
    private long? GetCurrentUserId()
    {
        try
        {
            // Get token from cookie
            var token = Request.Cookies["AuthToken"];

            // If no token in cookie, try from Authorization header
            if (string.IsNullOrEmpty(token))
            {
                var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                    token = authHeader.Substring("Bearer ".Length);
            }

            if (string.IsNullOrEmpty(token)) return null;

            // Try to get userId from token
            var userId = _tokenService.GetIdFromToken(token);
            return userId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCurrentUserId");
            return null;
        }
    }

    [HttpGet("{reportId}")]
    public async Task<IActionResult> GetReportById(long reportId)
    {
        try
        {
            var report = await _reportService.GetReportByIdAsync(reportId);
            var users = await _userService.GetUsersService();
            if (report == null)
                return NotFound(new ResponseDTO<ReportDetailDTO>
                {
                    IsSuccess = false,
                    Message = "Report not found!",
                    Result = null
                });

            var result = new ReportDetailDTO
            {
                Report = new ReportDTO
                {
                    ReportId = report.ReportId,
                    TargetId = report.TargetId,
                    TargetType = report.TargetType,
                    ReporterId = report.ReporterId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,
                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email
                        }
                        : null,
                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null,
                    TargetUser = report.TargetType == "User" || report.TargetType == "MemberGroup"
                        ? users.FirstOrDefault(u => u.UserId == report.TargetId) is var targetUser && targetUser != null
                            ? new UserDTO
                            {
                                UserId = targetUser.UserId,
                                FullName = targetUser.FullName,
                                Email = targetUser.Email,
                                ProfilePicture = targetUser.ProfilePicture
                            }
                            : null
                        : null
                }
            };

            // Lấy thêm thông tin của đối tượng bị báo cáo tùy theo type
            switch (report.TargetType)
            {
                case "User":
                    var user = await _userService.GetUserByIdService(report.TargetId);
                    if (user != null)
                        result.TargetUser = new UserDTO
                        {
                            UserId = user.UserId,
                            FullName = user.FullName,
                            Email = user.Email,
                            ProfilePicture = user.ProfilePicture
                        };
                    break;

                case "MemberGroup":
                    var member = await _groupMemberService.GetGroupMemberByIdService(report.TargetId);
                    if (member != null)
                    {
                        var memberGroup = await _groupService.GetGroupByIdService(member.GroupId);

                        // Gán thông tin người bị báo cáo vào TargetUser (hiển thị avatar)
                        result.Report.TargetUser = new UserDTO
                        {
                            UserId = member.UserId,
                            FullName = member.User?.FullName,
                            Email = member.User?.Email,
                            ProfilePicture = member.User?.ProfilePicture
                        };

                        // ✅ GÁN THÔNG TIN CHI TIẾT CỦA MEMBER VÀO `MemberGroup`
                        result.TargetGroupMember = new GroupMemberDTO
                        {
                            GroupMemberId = member.GroupMemberId,
                            GroupId = member.GroupId,
                            UserId = member.UserId,
                            JoinedAt = member.JoinedAt,
                            Role = member.Role,
                            IsActive = member.IsActive,
                            CreatedAt = member.CreatedAt,
                            UpdatedAt = member.UpdatedAt,
                            UpdatedBy = member.UpdatedBy,
                            DeletedBy = member.DeletedBy,
                            IsDeleted = member.IsDeleted,
                            Status = member.Status,
                            UserFullName = member.User?.FullName ?? "",
                            UserEmail = member.User?.Email ?? "",
                            UserProfilePicture = member.User?.ProfilePicture ?? ""
                        };

                        if (memberGroup != null)
                        {
                            var memberGroupCreator = await _userService.GetUserByIdService(memberGroup.CreatedBy);
                            result.TargetGroup = new GroupDTO
                            {
                                GroupId = memberGroup.GroupId,
                                Name = memberGroup.Name,
                                Description = memberGroup.Description,
                                CreatedAt = memberGroup.CreatedAt,
                                IsActive = memberGroup.IsActive,
                                UserFullName = memberGroupCreator?.FullName ?? "Admin",
                                UserEmail = memberGroupCreator?.Email ?? "System Created",
                                UserProfilePicture = memberGroupCreator?.ProfilePicture ?? "/img/avatar_main.jpg"
                            };
                        }
                    }

                    break;


                case "Post":
                    var post = await _postService.GetPostByIdAsync(report.TargetId);
                    if (post != null)
                        result.TargetPost = new PostDTO
                        {
                            PostId = post.PostId,
                            Content = post.Content,
                            CustomContent = post.CustomContent,
                            AccessModifier = post.AccessModifier,
                            GroupId = post.GroupId,
                            LikeCount = post.LikeCount,
                            CommentCount = post.Comments?.Count ?? 0,
                            CreatedAt = post.CreatedAt,
                            UpdatedAt = post.UpdatedAt,
                            IsDeleted = post.IsDeleted,
                            UserId = post.UserId,

                            // Thông tin người đăng bài
                            UserFullName = post.User?.FullName,
                            UserEmail = post.User?.Email,
                            UserProfilePicture = post.User?.ProfilePicture,

                            // Danh sách ảnh
                            ImageUrls = post.PostImages?.Select(img => img.ImageUrl).ToList()
                        };
                    break;


                case "Group":
                    var group = await _groupService.GetGroupByIdService(report.TargetId);
                    var groupCreator = await _userService.GetUserByIdService(group.CreatedBy);

                    if (group != null)
                        result.TargetGroup = new GroupDTO
                        {
                            GroupId = group.GroupId,
                            Name = group.Name,
                            Description = group.Description,
                            CreatedAt = group.CreatedAt,
                            IsActive = group.IsActive,
                            UserFullName = groupCreator?.FullName ?? "Admin",
                            UserEmail = groupCreator?.Email ?? "System Created",
                            UserProfilePicture = groupCreator?.ProfilePicture ?? "/img/avatar_main.jpg"
                        };
                    break;

                case "Comment":
                    var comment = await _commentService.GetCommentByIdService(report.TargetId);
                    if (comment != null)
                        result.TargetComment = new CommentDTO
                        {
                            CommentId = comment.CommentId,
                            Content = comment.Content,
                            CreatedAt = comment.CreatedAt,
                            UserId = comment.UserId,
                            UserFullName = comment.User?.FullName,
                            UserEmail = comment.User?.Email,
                            UserProfilePicture = comment.User?.ProfilePicture
                        };
                    break;

                case "Document":
                    if (report.DocumentId.HasValue)
                    {
                        var document = await _documentService.GetDocumentByIdService(report.DocumentId.Value);
                        if (document != null)
                            result.Document = new DocumentDTO
                            {
                                UserId = document.UserId,
                                CreatedBy = document.CreatedBy,
                                DocumentId = document.DocumentId,
                                Title = document.Title,
                                Description = document.Description,
                                CreatedAt = document.CreatedAt,
                                Status = document.Status,
                                SubjectName = document.Subject?.SubjectName,
                                UserFullName = document.User?.FullName,
                                UserEmail = document.User?.Email,
                                UserProfilePicture = document.User?.ProfilePicture
                            };
                    }

                    break;
            }

            return Ok(new ResponseDTO<ReportDetailDTO>
            {
                IsSuccess = true,
                Message = "Report detail fetched successfully",
                Result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching report with ID: {ReportId}", reportId);
            return BadRequest(new ResponseDTO<ReportDetailDTO>
            {
                IsSuccess = false,
                Message = "Unexpected error occurred.",
                Result = null
            });
        }
    }


    [HttpGet]
    public async Task<IActionResult> GetAllReports()
    {
        try
        {
            _logger.LogInformation("Fetching all reports...");

            var reports = await _reportService.GetAllReportsService();
            var users = await _userService.GetUsersService(); // Lấy danh sách user

            var reportDTOs = reports.Select(report =>
            {
                var targetUser = report.TargetType == "User" || report.TargetType == "MemberGroup"
                    ? users.FirstOrDefault(u => u.UserId == report.TargetId)
                    : null;

                var reporter = report.Reporter;
                var handler = report.Handler;

                return new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Reporter = reporter != null
                        ? new UserDTO
                        {
                            UserId = reporter.UserId,
                            FullName = reporter.FullName,
                            Email = reporter.Email,
                            ProfilePicture = reporter.ProfilePicture
                        }
                        : null,

                    Handler = handler != null
                        ? new AdminDTO
                        {
                            AdminId = handler.UserId,
                            FullName = handler.FullName,
                            Email = handler.Email
                        }
                        : null,

                    TargetUser = targetUser != null
                        ? new UserDTO
                        {
                            UserId = targetUser.UserId,
                            FullName = targetUser.FullName,
                            Email = targetUser.Email,
                            ProfilePicture = targetUser.ProfilePicture
                        }
                        : null
                };
            }).ToList();

            _logger.LogInformation("Successfully retrieved all reports.");
            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = reportDTOs,
                Message = "Successfully retrieved reports list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve reports list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the report list."
            });
        }
    }
    
    [HttpGet("search_report")]
    public async Task<IActionResult> SearchReport(string keyword)
    {
        try
        { 
            var reports = await _reportService.GetAllReportsService();
            var users = await _userService.GetUsersService(); // Lấy danh sách user

            var reportDTOs = reports.Select(report =>
            {
                var targetUser = report.TargetType == "User" || report.TargetType == "MemberGroup"
                    ? users.FirstOrDefault(u => u.UserId == report.TargetId)
                    : null;

                var reporter = report.Reporter;
                var handler = report.Handler;

                return new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Reporter = reporter != null
                        ? new UserDTO
                        {
                            UserId = reporter.UserId,
                            FullName = reporter.FullName,
                            Email = reporter.Email,
                            ProfilePicture = reporter.ProfilePicture
                        }
                        : null,

                    Handler = handler != null
                        ? new AdminDTO
                        {
                            AdminId = handler.UserId,
                            FullName = handler.FullName,
                            Email = handler.Email
                        }
                        : null,

                    TargetUser = targetUser != null
                        ? new UserDTO
                        {
                            UserId = targetUser.UserId,
                            FullName = targetUser.FullName,
                            Email = targetUser.Email,
                            ProfilePicture = targetUser.ProfilePicture
                        }
                        : null
                };
            }).ToList();

            _logger.LogInformation("Successfully retrieved all reports.");
            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = reportDTOs,
                Message = "Successfully retrieved reports list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve reports list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the report list."
            });
        }
    }


    [HttpGet("user-reports")]
    public async Task<IActionResult> GetAllUserReport()
    {
        try
        {
            _logger.LogInformation("Fetching all user reports...");

            var reports = await _reportService.GetAllReportsService();
            var users = await _userService.GetUsersService(); // ✅ Lấy toàn bộ Users (đảm bảo service này có)

            var userReports = new List<ReportDTO>();

            foreach (var report in reports.Where(r => r.TargetType == "User"))
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null,

                    // ✅ Gán thêm thông tin người bị report
                    TargetUser = users.FirstOrDefault(u => u.UserId == report.TargetId) != null
                        ? new UserDTO
                        {
                            UserId = report.TargetId,
                            FullName = users.First(u => u.UserId == report.TargetId).FullName,
                            Email = users.First(u => u.UserId == report.TargetId).Email
                        }
                        : null
                };

                userReports.Add(dto);
            }

            _logger.LogInformation("Successfully retrieved all user reports.");

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = userReports,
                Message = "Successfully retrieved user report list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve user report list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the user report list."
            });
        }
    }

    [HttpGet("document-reports")]
    public async Task<IActionResult> GetAllDocumentReport()
    {
        try
        {
            _logger.LogInformation("Fetching all document reports...");

            var reports = await _reportService.GetAllReportsService();
            var documents = await _documentService.GetAllDocumentsService();
            var users = await _userService.GetUsersService(); // ✅ Lấy toàn bộ Users (đảm bảo service này có)


            var documentReports = new List<ReportDTO>();

            foreach (var report in reports.Where(r => r.TargetType == "Document"))
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null,

                    // ✅ Gán thêm thông tin người bị report
                    TargetUser = users.FirstOrDefault(u => u.UserId == report.TargetId) != null
                        ? new UserDTO
                        {
                            UserId = report.TargetId,
                            FullName = users.First(u => u.UserId == report.TargetId).FullName,
                            Email = users.First(u => u.UserId == report.TargetId).Email
                        }
                        : null
                };

                documentReports.Add(dto);
            }

            _logger.LogInformation("Successfully retrieved all document reports.");

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = documentReports,
                Message = "Successfully retrieved document report list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve document report list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the document report list."
            });
        }
    }

    [HttpGet("group-reports")]
    public async Task<IActionResult> GetAllGroupReport()
    {
        try
        {
            _logger.LogInformation("Fetching all group reports...");

            var reports = await _reportService.GetAllReportsService();

            var groupReports = new List<ReportDTO>();

            foreach (var report in reports.Where(r => r.TargetType == "Group"))
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Group = report.Group != null
                        ? new GroupDTO
                        {
                            GroupId = report.Group.GroupId,
                            Name = report.Group.Name
                        }
                        : null,

                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null
                };

                groupReports.Add(dto);
            }

            _logger.LogInformation("Successfully retrieved all group reports.");

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = groupReports,
                Message = "Successfully retrieved group report list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve group report list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the group report list."
            });
        }
    }

    [HttpGet("member-group-reports")]
    public async Task<IActionResult> GetAllMemberGroupReport()
    {
        try
        {
            _logger.LogInformation("Fetching all member group reports...");

            var reports = await _reportService.GetAllReportsService();

            var memberGroupReports = new List<ReportDTO>();

            foreach (var report in reports.Where(r => r.TargetType == "MemberGroup"))
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Group = report.Group != null
                        ? new GroupDTO
                        {
                            GroupId = report.Group.GroupId,
                            Name = report.Group.Name
                        }
                        : null,

                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null
                };

                memberGroupReports.Add(dto);
            }

            _logger.LogInformation("Successfully retrieved all member group reports.");

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = memberGroupReports,
                Message = "Successfully retrieved member group report list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve member group report list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the member group report list."
            });
        }
    }


    [HttpGet("post-reports")]
    public async Task<IActionResult> GetAllPostReport()
    {
        try
        {
            _logger.LogInformation("Fetching all post reports...");

            var reports = await _reportService.GetAllReportsService();
            var users = await _userService.GetUsersService();

            var postReports = new List<ReportDTO>();

            foreach (var report in reports.Where(r => r.TargetType == "Post"))
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null,

                    // ✅ Gán thêm thông tin người bị report
                    TargetUser = users.FirstOrDefault(u => u.UserId == report.TargetId) != null
                        ? new UserDTO
                        {
                            UserId = report.TargetId,
                            FullName = users.First(u => u.UserId == report.TargetId).FullName,
                            Email = users.First(u => u.UserId == report.TargetId).Email
                        }
                        : null
                };

                postReports.Add(dto);
            }

            _logger.LogInformation("Successfully retrieved all post reports.");

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = postReports,
                Message = "Successfully retrieved post report list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve post report list.");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the post report list."
            });
        }
    }


    [HttpGet("reports/pagination")]
    public async Task<IActionResult> GetReportsPagination(
        string targetType, int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching paginated reports for {TargetType}...", targetType);

            if (string.IsNullOrWhiteSpace(targetType))
                return BadRequest(new { message = "TargetType is required." });

            targetType = targetType.Trim();

            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var allReports = await _reportService.GetAllReportsService();
            var filteredReports = allReports
                .Where(r => r.TargetType.Equals(targetType, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var totalItems = filteredReports.Count;
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            var paginatedReports = filteredReports
                .Skip(offset)
                .Take(limit)
                .ToList();

            // Dữ liệu bổ sung (nếu cần)
            var groups = await _groupService.GetAllGroupsService();
            var users = await _userService.GetUsersService();

            var reportDTOs = new List<ReportDTO>();

            foreach (var report in paginatedReports)
            {
                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    Group = report.TargetType.Equals("Group", StringComparison.OrdinalIgnoreCase)
                        ? groups.FirstOrDefault(g => g.GroupId == report.TargetId) is var group && group != null
                            ? new GroupDTO
                            {
                                GroupId = group.GroupId,
                                Name = group.Name,
                                IsActive = group.IsActive
                            }
                            : null
                        : null,


                    Reporter = report.Reporter != null
                        ? new UserDTO
                        {
                            UserId = report.Reporter.UserId,
                            FullName = report.Reporter.FullName,
                            Email = report.Reporter.Email,
                            ProfilePicture = report.Reporter.ProfilePicture
                        }
                        : null,

                    Handler = report.Handler != null
                        ? new AdminDTO
                        {
                            AdminId = report.Handler.UserId,
                            FullName = report.Handler.FullName,
                            Email = report.Handler.Email
                        }
                        : null,

                    TargetUser = report.TargetType == "User" || report.TargetType == "MemberGroup"
                        ? users.FirstOrDefault(u => u.UserId == report.TargetId) is var targetUser && targetUser != null
                            ? new UserDTO
                            {
                                UserId = targetUser.UserId,
                                FullName = targetUser.FullName,
                                Email = targetUser.Email,
                                ProfilePicture = targetUser.ProfilePicture
                            }
                            : new UserDTO
                            {
                                UserId = 0,
                                FullName = "Unknown",
                                Email = "",
                                ProfilePicture = "/img/avatar_main.jpg"
                            }
                        : null
                };

                if (report.TargetType.Equals("Post", StringComparison.OrdinalIgnoreCase))
                {
                    var post = await _postService.GetPostByIdAsync(report.TargetId);
                    if (post != null)
                        dto.TargetPost = new PostDTO
                        {
                            PostId = post.PostId,
                            Content = post.Content,
                            CreatedAt = post.CreatedAt
                        };
                }


                reportDTOs.Add(dto);
            }

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = reportDTOs,
                Message = $"Successfully retrieved {targetType} report list.",
                Pagination = new PaginationDTO
                {
                    Page = page,
                    Limit = limit,
                    TotalItems = totalItems,
                    TotalPages = totalPages
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve reports for {TargetType} with pagination.", targetType);
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the report list."
            });
        }
    }


    [HttpPost]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportDTO reportDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated when trying to submit report");
                return Unauthorized(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            // Validate target type
            if (!IsValidTargetType(reportDto.TargetType))
                return BadRequest(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "Invalid target type",
                    IsSuccess = false
                });

            // Validate report reason
            if (string.IsNullOrWhiteSpace(reportDto.Reason) || reportDto.Reason.Length < 10)
                return BadRequest(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "Please provide a detailed reason for your report (at least 10 characters)",
                    IsSuccess = false
                });
            // Handle Document-specific validation
            if (reportDto.TargetType == "Document" && reportDto.DocumentId == Guid.Empty)
                return BadRequest(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "DocumentId is required for target type Document",
                    IsSuccess = false
                });
            bool targetExists;
            if (reportDto.TargetType == "Document")
                targetExists = await TargetExists(reportDto.TargetType, 0, reportDto.DocumentId);
            else
                targetExists = await TargetExists(reportDto.TargetType, reportDto.TargetId);


            // Check if target exists
            if (!targetExists)
                return NotFound(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = $"The {reportDto.TargetType.ToLower()} you're trying to report doesn't exist",
                    IsSuccess = false
                });


            if (reportDto.TargetType != "Document")
            {
                if (await _reportService.CheckIfUserReportedTargetAsync(userId.Value, reportDto.TargetType, reportDto.TargetId))
                    return BadRequest(new ResponseDTO<ReportBasicInfo>
                    {
                        Result = null,
                        Message = $"You have already reported this {reportDto.TargetType.ToLower()}",
                        IsSuccess = false
                    });
            }
            else
            {
                // For documents, check using DocumentId instead
                if (await _reportService.CheckIfUserReportedDocumentAsync(userId.Value, reportDto.TargetType,
             reportDto.DocumentId))
                    return BadRequest(new ResponseDTO<ReportBasicInfo>
                    {
                        Result = null,
                        Message = $"You have already reported this {reportDto.TargetType.ToLower()}",
                        IsSuccess = false
                    });
            }

            // Create report
            var report = new Report
            {
                ReporterId = userId.Value,
                TargetType = reportDto.TargetType,
                TargetId = reportDto.TargetType == "Document" ? 0 : reportDto.TargetId,
                DocumentId = reportDto.TargetType == "Document" ? reportDto.DocumentId : null,
                GroupId = reportDto.GroupId,
                Reason = reportDto.Reason
            };

            var createdReport = await _reportService.CreateReportAsync(report);

            if (createdReport != null)
            {
                var reporter = await _userService.GetUserByIdService(userId.Value);

                var reportInfo = new ReportBasicInfo
                {
                    ReportId = createdReport.ReportId,
                    TargetType = createdReport.TargetType,
                    TargetId = createdReport.TargetId,
                    DocumentId = createdReport.DocumentId.GetValueOrDefault(),
                    Reason = createdReport.Reason,
                    Status = createdReport.Status ?? "Pending",
                    ReporterId = createdReport.ReporterId,
                    ReporterFullName = reporter?.FullName ?? "Unknown User",
                    GroupId = createdReport.GroupId,
                    CreatedAt = createdReport.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                };

                _logger.LogInformation("Report created successfully: {ReportId}", createdReport.ReportId);

                return Ok(new ResponseDTO<ReportBasicInfo>
                {
                    Result = reportInfo,
                    Message = "Report submitted successfully",
                    IsSuccess = true
                });
            }

            return StatusCode(500, new ResponseDTO<ReportBasicInfo>
            {
                Result = null,
                Message = "Failed to create report",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating report");
            return StatusCode(500, new ResponseDTO<ReportBasicInfo>
            {
                Result = null,
                Message = "Error submitting report",
                IsSuccess = false
            });
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetReportsByUser(long userId, int page = 1, int pageSize = 10)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return Unauthorized(new ResponseDTO<List<ReportBasicInfo>>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });

            // Only allow users to see their own reports unless they're admin
            if (currentUserId.Value != userId) return Forbid("You can only view your own reports");

            var reports = await _reportService.GetReportsByUserIdAsync(userId);

            var reportInfos = reports
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new ReportBasicInfo
                {
                    ReportId = r.ReportId,
                    TargetType = r.TargetType,
                    TargetId = r.TargetId,
                    Reason = r.Reason,
                    Status = r.Status,
                    ReporterId = r.ReporterId,
                    ReporterFullName = r.Reporter?.FullName,
                    HandlerId = r.HandlerId,
                    HandlerFullName = r.Handler?.FullName,
                    GroupId = r.GroupId,
                    GroupName = r.Group?.Name,
                    CreatedAt = r.CreatedAt.Value,
                    UpdatedAt = r.UpdatedAt
                }).ToList();

            _logger.LogInformation("Retrieved {Count} reports for user {UserId}", reportInfos.Count, userId);

            return Ok(new ResponseDTO<List<ReportBasicInfo>>
            {
                Result = reportInfos,
                Message = "Reports retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reports for user {UserId}", userId);
            return StatusCode(500, new ResponseDTO<List<ReportBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving reports",
                IsSuccess = false
            });
        }
    }

    [HttpGet("target/{targetType}/{targetId}")]
    public async Task<IActionResult> GetReportsByTarget(string targetType, long targetId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return Unauthorized(new ResponseDTO<List<ReportBasicInfo>>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });

            if (!IsValidTargetType(targetType))
                return BadRequest(new ResponseDTO<List<ReportBasicInfo>>
                {
                    Result = null,
                    Message = "Invalid target type",
                    IsSuccess = false
                });

            var reports = await _reportService.GetReportsByTargetAsync(targetType, targetId);

            var reportInfos = reports.Select(r => new ReportBasicInfo
            {
                ReportId = r.ReportId,
                TargetType = r.TargetType,
                TargetId = r.TargetId,
                Reason = r.Reason,
                Status = r.Status,
                ReporterId = r.ReporterId,
                ReporterFullName = r.Reporter?.FullName,
                HandlerId = r.HandlerId,
                HandlerFullName = r.Handler?.FullName,
                GroupId = r.GroupId,
                GroupName = r.Group?.Name,
                CreatedAt = r.CreatedAt.Value,
                UpdatedAt = r.UpdatedAt
            }).ToList();

            _logger.LogInformation("Retrieved {Count} reports for {TargetType} {TargetId}",
                reportInfos.Count, targetType, targetId);

            return Ok(new ResponseDTO<List<ReportBasicInfo>>
            {
                Result = reportInfos,
                Message = "Reports retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reports for {TargetType} {TargetId}", targetType, targetId);
            return StatusCode(500, new ResponseDTO<List<ReportBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving reports",
                IsSuccess = false
            });
        }
    }

    [HttpPut("{reportId}/status")]
    public async Task<IActionResult> UpdateReportStatus(long reportId, [FromBody] UpdateReportStatusDTO updateDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return Unauthorized(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });

            // TODO: Add authorization check for admin/moderator role

            var updatedReport = await _reportService.UpdateReportStatusAsync(
                reportId, updateDto.Status, currentUserId.Value);

            if (updatedReport == null)
                return NotFound(new ResponseDTO<ReportBasicInfo>
                {
                    Result = null,
                    Message = "Report not found",
                    IsSuccess = false
                });

            var reportInfo = new ReportBasicInfo
            {
                ReportId = updatedReport.ReportId,
                TargetType = updatedReport.TargetType,
                TargetId = updatedReport.TargetId,
                Reason = updatedReport.Reason,
                Status = updatedReport.Status,
                ReporterId = updatedReport.ReporterId,
                HandlerId = updatedReport.HandlerId,
                UpdatedAt = updatedReport.UpdatedAt
            };

            _logger.LogInformation("Report status updated successfully: {ReportId}", reportId);

            return Ok(new ResponseDTO<ReportBasicInfo>
            {
                Result = reportInfo,
                Message = "Report status updated successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating report status");
            return StatusCode(500, new ResponseDTO<ReportBasicInfo>
            {
                Result = null,
                Message = "Error updating report status",
                IsSuccess = false
            });
        }
    }

    private bool IsValidTargetType(string targetType)
    {
        string[] validTypes = { "Post", "Comment", "User", "Group", "MemberGroup", "Document" };
        return validTypes.Contains(targetType);
    }

    private async Task<bool> TargetExists(string targetType, long targetId, Guid? documentId = null)
    {
        switch (targetType)
        {
            case "Post":
                var post = await _postService.GetPostByIdAsync(targetId);
                return post != null && !post.IsDeleted.GetValueOrDefault();

            case "Comment":
                var comment = await _commentService.GetCommentByIdService(targetId);
                return comment != null && !comment.IsDeleted.GetValueOrDefault();

            case "User":
                var user = await _userService.GetUserByIdService(targetId);
                return user != null;

            case "Group":
                // Implement check based on your group service
                var group = await _groupService.GetGroupByIdService(targetId);
                return group != null && !group.IsDeleted.GetValueOrDefault();
            //return true; // Placeholder
            case "MemberGroup":
                // Implement check based on your group service
                // var group = await _groupService.GetGroupByIdAsync(targetId);
                // return group != null && !group.IsDeleted.GetValueOrDefault();
                return true; // Placeholder
            case "Document":
                if (!documentId.HasValue) return false;
                var doc = await _documentService.GetDocumentByIdService(documentId.Value);
                return doc != null && !doc.IsDeleted.GetValueOrDefault();


            default:
                return false;
        }
    }

    [HttpPut("update-status")]
    public async Task<IActionResult> UpdateReportStatus([FromBody] ReportDTO reportDto)
    {
        try
        {
            var handlerId = GetCurrentUserId(); // L?y ID ng??i x? lý (handler)
            if (handlerId == null || handlerId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to update report status.");
                return Unauthorized(new ResponseDTO<ReportDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Updating status of report with ID: {ReportId}", reportDto.ReportId);

            // Ki?m tra báo cáo có t?n t?i không
            var existingReport = await _reportService.GetReportByIdAsync(reportDto.ReportId);
            if (existingReport == null)
            {
                _logger.LogWarning("Report not found with ID: {ReportId}", reportDto.ReportId);
                return NotFound(new ResponseDTO<ReportDTO>
                {
                    IsSuccess = false,
                    Message = "Report not found with the provided ID.",
                    Result = null
                });
            }

            // C?p nh?t status và ng??i x? lý
            existingReport.Status = reportDto.Status;
            existingReport.HandlerId = handlerId.Value;
            existingReport.UpdatedAt = DateTime.Now;
            existingReport.UpdatedBy = handlerId.Value;

            var updatedReport = await _reportService.UpdateReportStatusAsync(
                existingReport.ReportId,
                existingReport.Status!,
                existingReport.HandlerId.Value
            );

            _logger.LogInformation("Report status updated successfully for ID: {ReportId}", reportDto.ReportId);

            // Ánh x? l?i DTO n?u c?n
            reportDto.HandlerId = updatedReport.HandlerId;
            reportDto.Status = updatedReport.Status;
            reportDto.UpdatedAt = updatedReport.UpdatedAt;
            reportDto.UpdatedBy = updatedReport.UpdatedBy;

            return Ok(new ResponseDTO<ReportDTO>
            {
                IsSuccess = true,
                Message = "Report status updated successfully.",
                Result = reportDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the report status.");
            return BadRequest(new ResponseDTO<ReportDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the report status.",
                Result = null
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchReports(
      [FromQuery] string? reason = null,
      [FromQuery] string? status = null,
      [FromQuery] string? targetType = null)
    {
        try
        {
            _logger.LogInformation("Searching reports with filters: reason={Reason}, status={Status}, targetType={TargetType}", reason, status, targetType);

            // Lấy danh sách reports từ service
            var reports = await _reportService.SearchReportsAsync(reason, status, targetType);

            // Lấy danh sách user để mapping TargetUser/Reporter
            var users = await _userService.GetUsersService();

            var reportDTOs = new List<ReportDTO>();

            foreach (var report in reports)
            {
                var reporter = report.Reporter;
                var handler = report.Handler;

                // TargetUser chỉ áp dụng với User hoặc MemberGroup
                var targetUser = report.TargetType == "User" || report.TargetType == "MemberGroup"
                    ? users.FirstOrDefault(u => u.UserId == report.TargetId)
                    : null;

                var dto = new ReportDTO
                {
                    ReportId = report.ReportId,
                    ReporterId = report.ReporterId,
                    TargetType = report.TargetType,
                    TargetId = report.TargetId,
                    GroupId = report.GroupId,
                    Reason = report.Reason,
                    Status = report.Status,
                    HandlerId = report.HandlerId,
                    CreatedAt = report.CreatedAt,
                    UpdatedAt = report.UpdatedAt,
                    UpdatedBy = report.UpdatedBy,
                    DeletedBy = report.DeletedBy,
                    IsDeleted = report.IsDeleted,

                    // Reporter (User báo cáo)
                    Reporter = reporter != null
                        ? new UserDTO
                        {
                            UserId = reporter.UserId,
                            FullName = reporter.FullName,
                            Email = reporter.Email,
                            ProfilePicture = reporter.ProfilePicture
                        }
                        : null,

                    // Handler (Admin xử lý)
                    Handler = handler != null
                        ? new AdminDTO
                        {
                            AdminId = handler.UserId,
                            FullName = handler.FullName,
                            Email = handler.Email
                        }
                        : null,

                    // TargetUser
                    TargetUser = targetUser != null
                        ? new UserDTO
                        {
                            UserId = targetUser.UserId,
                            FullName = targetUser.FullName,
                            Email = targetUser.Email,
                            ProfilePicture = targetUser.ProfilePicture
                        }
                        : null
                };

                // Nếu target là Post thì lấy PostDTO
                if (report.TargetType.Equals("Post", StringComparison.OrdinalIgnoreCase))
                {
                    var post = await _postService.GetPostByIdAsync(report.TargetId);
                    if (post != null)
                    {
                        dto.TargetPost = new PostDTO
                        {
                            PostId = post.PostId,
                            Content = post.Content,
                            CreatedAt = post.CreatedAt
                        };
                    }
                }

                if (report.TargetType.Equals("Group", StringComparison.OrdinalIgnoreCase))
                {
                    var group = await _groupService.GetGroupByIdService(report.TargetId);
                    if (group != null)
                    {
                        dto.Group = new GroupDTO
                        {
                            GroupId = group.GroupId,
                            Name = group.Name,
                            IsActive = group.IsActive
                        };
                    }
                }

                reportDTOs.Add(dto);
            }

            _logger.LogInformation("Search completed successfully. Found {Count} reports.", reportDTOs.Count);

            return Ok(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = true,
                Result = reportDTOs,
                Message = "Search completed successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during report search");
            return BadRequest(new ResponseDTO<List<ReportDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred during the search."
            });
        }
    }



}