using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Models;
using Services.IService;
using Services.Service;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PartnerFindingController : ControllerBase
{
    private readonly FileService _fileService;
    private readonly ILogger<PartnerFindingController> _logger;
    private readonly IPartnerFindingMemberService _partnerFindingMemberService;
    private readonly IPartnerFindingService _partnerFindingService;
    private readonly ISmtpService _smtpService;
    private readonly TokenService _tokenService;
    private readonly IUserService _userService;

    public PartnerFindingController(ILogger<PartnerFindingController> logger,
        IPartnerFindingService partnerFindingService,
        FileService fileService,
        TokenService tokenService,
        IPartnerFindingMemberService partnerFindingMemberService,
        ISmtpService smtpService,
        IUserService userService)
    {
        _partnerFindingService = partnerFindingService;
        _logger = logger;
        _fileService = fileService;
        _tokenService = tokenService;
        _partnerFindingMemberService = partnerFindingMemberService;
        _smtpService = smtpService;
        _userService = userService;
    }

    private long? GetCurrentUserId()
    {
        try
        {
            var token = Request.Cookies["AuthToken"];

            if (string.IsNullOrEmpty(token))
            {
                var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                    token = authHeader.Substring("Bearer ".Length);
            }

            if (string.IsNullOrEmpty(token)) return null;

            var userId = _tokenService.GetIdFromToken(token);
            return userId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCurrentUserId: {Message}", ex.Message);
            return null;
        }
    }

    private int? GetTokenFromHeader()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            var currentUserId = _tokenService.GetIdFromToken(token);

            _logger.LogInformation("Extracted user ID from token: {UserId}", currentUserId);
            return currentUserId;
        }

        _logger.LogWarning("Authorization header missing or invalid.");
        return null;
    }

    [HttpGet]
    public async Task<ActionResult> GetAll()
    {
        var posts = await _partnerFindingService.GetAllPartnerFindingPostsService();

        var membersByPostId = new Dictionary<long, List<PartnerFindingPostMember>>();


        foreach (var post in posts)
        {
            var postMembers =
                await _partnerFindingMemberService
                    .GetListPartnerFindingMemberByPostIdService(post.PartnerFindingPostId);
            membersByPostId[post.PartnerFindingPostId] = postMembers;
        }

        var dtos = posts.Select(post => ToDTO(post,
                membersByPostId.GetValueOrDefault(post.PartnerFindingPostId, new List<PartnerFindingPostMember>())))
            .ToList();

        return Ok(new ResponseDTO<List<PartnerFindingPostDTO>>
        {
            Result = dtos,
            IsSuccess = true,
            Message = "Success"
        });
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllPartnerFindingPostsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching partner finding posts with pagination...");

            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var partnerFindingPosts =
                await _partnerFindingService.GetPartnerFindingPostsWithPaginationService(offset, limit);

            var partnerFindingPostDTOs = partnerFindingPosts.Select(post => new PartnerFindingPostDTO
            {
                PartnerFindingPostId = post.PartnerFindingPostId,
                Title = post.Title,
                Description = post.Description,
                Requirements = post.Requirements,
                CreatedBy = post.CreatedBy,
                Status = post.Status,
                CreatedAt = post.CreateAt,
                UpdatedAt = post.UpdateAt,
                IsDeleted = post.IsDelete ?? false,

                UserFullName = post.CreatedByNavigation?.FullName ?? "Người dùng",
                UserProfilePicture = post.CreatedByNavigation?.ProfilePicture ?? "/img/avatar_main.jpg",
                UserEmail = post.CreatedByNavigation?.Email ?? "Email"
            }).ToList();


            var totalItems = await _partnerFindingService.GetTotalPartnerFindingPostsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved partner finding posts with pagination.");

            return Ok(new ResponseDTO<List<PartnerFindingPostDTO>>
            {
                IsSuccess = true,
                Result = partnerFindingPostDTOs,
                Message = "Successfully retrieved partner finding post list.",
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
            _logger.LogError(ex, "Failed to retrieve partner finding post list with pagination.");
            return BadRequest(new ResponseDTO<List<PartnerFindingPostDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the partner finding post list."
            });
        }
    }


    [HttpGet("{id}")]
    public async Task<ActionResult> GetById(long id)
    {
        var post = await _partnerFindingService.GetPartnerFindingPostByIdService(id);
        if (post == null)
        {
            _logger.LogWarning("PartnerFindingPost with ID {Id} not found.", id);
            return NotFound(new ResponseDTO<PartnerFindingPostDTO>
            {
                Result = null,
                IsSuccess = false,
                Message = "PartnerFindingPost not found"
            });
        }

        var postMembers =
            await _partnerFindingMemberService.GetListPartnerFindingMemberByPostIdService(post.PartnerFindingPostId);

        return Ok(new ResponseDTO<PartnerFindingPostDTO>
        {
            Result = ToDTO(post, postMembers),
            IsSuccess = true,
            Message = "Success"
        });
    }

    [HttpGet("getbyuser/{userId}")]
    public async Task<ActionResult> GetByUser(long userId)
    {
        var posts = await _partnerFindingService.GetPartnerFindingPostsByUserService(userId);
        var dtos = posts.Select(ToDTO).ToList();
        return Ok(new ResponseDTO<List<PartnerFindingPostDTO>>
        {
            Result = dtos,
            IsSuccess = true,
            Message = "Success"
        });
    }

    [HttpGet("status/{status}")]
    public async Task<ActionResult> GetByStatus(string status)
    {
        var posts = await _partnerFindingService.GetPartnerFindingPostsByStatusService(status);
        var dtos = posts.Select(ToDTO).ToList();
        return Ok(new ResponseDTO<List<PartnerFindingPostDTO>>
        {
            Result = dtos,
            IsSuccess = true,
            Message = "Success"
        });
    }

    [HttpPost("CreateWithListMember")]
    public async Task<ActionResult> Create([FromBody] PartnerFindingPostDTO dto)
    {
        if (dto == null)
        {
            _logger.LogWarning("Create failed: Missing PartnerFindingPost data.");
            return BadRequest(new ResponseDTO<PartnerFindingPostDTO>
            {
                Result = null,
                Message = "Invalid client request!",
                IsSuccess = false
            });
        }

        if (dto.CreatedBy <= 0)
        {
            var userId = GetTokenFromHeader();
            if (userId == null)
                return Unauthorized(new ResponseDTO<PartnerFindingPostDTO>
                {
                    Result = null,
                    IsSuccess = false,
                    Message = "Unauthorized"
                });
            dto.CreatedBy = userId.Value;
        }

        var postEntity = ToEntity(dto);

        var memberEntities = dto.PartnerPostMembers?.Select(ToMemberEntity).ToList() ??
                             new List<PartnerFindingPostMember>();

        var createdPost = await _partnerFindingService.CreatePartnerFindingPostService(postEntity, memberEntities);

        return Ok(new ResponseDTO<PartnerFindingPostDTO>
        {
            Result = ToDTO(createdPost),
            IsSuccess = true,
            Message = "PartnerFindingPost created successfully"
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(long id, [FromBody] PartnerFindingPostDTO dto)
    {
        try
        {
            if (id != dto.PartnerFindingPostId)
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "PartnerFindingPost ID mismatch",
                    Result = null
                });

            _logger.LogInformation("Updating PartnerFindingPost {PostId} with {MemberCount} members",
                id, dto.PartnerPostMembers?.Count ?? 0);

            // Convert DTO to entity
            var entity = ToEntity(dto);

            // Convert member DTOs to entities
            var memberEntities = dto.PartnerPostMembers?.Select(memberDto => ToMemberEntity(memberDto)).ToList()
                                 ?? new List<PartnerFindingPostMember>();

            // Update post basic info first
            var updated = await _partnerFindingService.UpdatePartnerFindingPostService(entity);

            // Handle members update - Full Replace approach
            if (dto.PartnerPostMembers != null)
            {
                // 1. Delete all existing members for this post
                await _partnerFindingMemberService.DeletePartnerFindingMemberByPostIdService(id);
                _logger.LogInformation("Deleted all existing members for post {PostId}", id);

                // 2. Add new members if any
                if (memberEntities.Any())
                {
                    // Set proper IDs and timestamps for new members
                    foreach (var member in memberEntities)
                    {
                        member.PartnerFindingPostId = id;
                        member.CreateAt = DateTime.Now;
                        member.UpdateAt = DateTime.Now;
                        member.Status = member.Status ?? "Active";
                    }

                    await _partnerFindingMemberService.CreateListPartnerFindingMemberService(memberEntities);
                    _logger.LogInformation("Added {MemberCount} new members to post {PostId}",
                        memberEntities.Count, id);
                }
            }

            // Get updated members to include in response
            var updatedMembers = await _partnerFindingMemberService.GetListPartnerFindingMemberByPostIdService(id);

            return Ok(new ResponseDTO<PartnerFindingPostDTO>
            {
                Result = ToDTO(updated, updatedMembers),
                IsSuccess = true,
                Message = $"PartnerFindingPost updated successfully with {updatedMembers.Count} members"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating PartnerFindingPost with ID {PostId}", id);
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = $"Internal server error: {ex.Message}",
                Result = null
            });
        }
    }

    [HttpPost("request-join")]
    public async Task<IActionResult> RequestToJoinUser([FromBody] RequestJoinPartnerDTO data)
    {
        try
        {
            if (data == null)
            {
                _logger.LogWarning("RequestToJoinUser failed: Missing request data.");
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Dữ liệu yêu cầu không hợp lệ",
                    Result = null
                });
            }


            var post = await _partnerFindingService.GetPartnerFindingPostByIdService(data.PartnerFindingPostId);
            if (post == null)
            {
                _logger.LogWarning("PartnerFindingPost with ID {PostId} not found.", data.PartnerFindingPostId);
                return NotFound(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Không tìm thấy bài viết",
                    Result = null
                });
            }

            var postOwner = await _userService.GetUserByIdService(post.CreatedBy);
            if (postOwner == null || string.IsNullOrEmpty(postOwner.Email))
            {
                _logger.LogWarning("Post owner not found or email missing for post {PostId}",
                    data.PartnerFindingPostId);
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Không thể gửi email đến chủ bài viết",
                    Result = null
                });
            }


            var subject = $"Yêu cầu tham gia nhóm: {post.Title}";
            var emailContent = CreateEmailContent(data, post, postOwner);

            await _smtpService.SendMailAsync(postOwner.Email, subject, emailContent);

            _logger.LogInformation(
                "Request to join partner sent successfully. Post ID: {PostId}, Requester: {RequesterName}",
                data.PartnerFindingPostId, data.FullName);

            return Ok(new ResponseDTO<string>
            {
                Result = "Success",
                IsSuccess = true,
                Message = "Yêu cầu tham gia đã được gửi thành công"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing join request for post {PostId}",
                data?.PartnerFindingPostId);
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Đã xảy ra lỗi khi gửi yêu cầu",
                Result = null
            });
        }
    }


    private string CreateEmailContent(RequestJoinPartnerDTO data, PartnerFindingPost post, User postOwner)
    {
        var userProfileLink = $"https://localhost:8888/user/profile/{data.UserID}";
        var currentUserId = GetTokenFromHeader();
        if (currentUserId.HasValue)
            // Bạn có thể tạo link profile ở đây nếu cần
            userProfileLink = $"https://localhost:8888/user/profile/{currentUserId.Value}";

        var emailHtml = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #3b82f6; color: white; padding: 20px; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f8fafc; padding: 30px; border-radius: 0 0 8px 8px; }}
                    .info-card {{ background-color: white; padding: 20px; margin: 15px 0; border-radius: 6px; border-left: 4px solid #3b82f6; }}
                    .contact-info {{ background-color: #e0f2fe; padding: 15px; border-radius: 6px; margin: 15px 0; }}
                    .description-box {{ background-color: #f1f5f9; padding: 15px; border-radius: 6px; border: 1px solid #cbd5e1; }}
                    .btn {{ display: inline-block; background-color: #3b82f6; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; margin: 10px 5px; }}
                    .btn:hover {{ background-color: #2563eb; }}
                    .footer {{ text-align: center; margin-top: 30px; color: #64748b; font-size: 14px; }}
                    h2 {{ color: #1e40af; margin-bottom: 15px; }}
                    .highlight {{ color: #3b82f6; font-weight: bold; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>🤝 Yêu cầu tham gia nhóm</h1>
                        <p>Có người muốn tham gia bài viết của bạn!</p>
                    </div>
                    
                    <div class='content'>
                        <p>Xin chào <strong>{postOwner.FullName}</strong>,</p>
                        
                        <div class='info-card'>
                            <h2>📋 Thông tin bài viết</h2>
                            <p><strong>Tiêu đề:</strong> <span class='highlight'>{post.Title}</span></p>
                            <p><strong>Mô tả:</strong> {post.Description ?? "Không có mô tả"}</p>
                            <p><strong>Yêu cầu:</strong> {post.Requirements ?? "Không có yêu cầu cụ thể"}</p>
                        </div>

                        <div class='info-card'>
                            <h2>👤 Thông tin người yêu cầu</h2>
                            <p><strong>Họ tên:</strong> ";

        // Thêm link profile nếu có
        if (!string.IsNullOrEmpty(userProfileLink))
            emailHtml += $"<a href='{userProfileLink}' class='highlight'>{data.FullName}</a>";
        else
            emailHtml += $"<span class='highlight'>{data.FullName}</span>";

        emailHtml += $@"</p>
                                                
                            <div class='contact-info'>
                                <p><strong>📞 Số điện thoại:</strong> <a href='tel:{data.PhoneNumber}'>{data.PhoneNumber}</a></p>
                                <p><strong>📧 Email:</strong> <a href='mailto:{data.Email}'>{data.Email}</a></p>
                            </div>
                        </div>

                        <div class='info-card'>
                            <h2>💬 Lời giới thiệu</h2>
                            <div class='description-box'>
                                <p>{data.Description.Replace("\n", "<br>")}</p>
                            </div>
                        </div>

                        <div style='text-align: center; margin: 30px 0;'>
                            <h3>Bạn muốn làm gì?</h3>
                            <a href='mailto:{data.Email}?subject=Phản hồi yêu cầu tham gia: {post.Title}&body=Xin chào {data.FullName},%0D%0A%0D%0ATôi đã xem yêu cầu tham gia nhóm của bạn...' class='btn'>
                                ✉️ Phản hồi qua Email
                            </a>
                            <a href='tel:{data.PhoneNumber}' class='btn'>
                                📞 Gọi điện trực tiếp
                            </a>
                        </div>

                        <div class='info-card'>
                            <h2>📌 Lưu ý</h2>
                            <ul>
                                <li>Hãy phản hồi sớm để không làm người ta chờ đợi</li>
                                <li>Bạn có thể liên hệ trực tiếp qua email hoặc số điện thoại</li>
                                <li>Nếu đồng ý, hãy chia sẻ thêm thông tin về dự án và vai trò</li>
                                <li>Nếu từ chối, hãy lịch sự giải thích lý do</li>
                            </ul>
                        </div>
                    </div>

                    <div class='footer'>
                        <p>Email này được gửi tự động từ hệ thống Partner Finding</p>
                        <p>Thời gian: {DateTime.Now:dd/MM/yyyy HH:mm}</p>
                    </div>
                </div>
            </body>
            </html>";

        return emailHtml;
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(long id)
    {
        await _partnerFindingService.DeletePartnerFindingPostService(id);
        return Ok(new ResponseDTO<string>
        {
            IsSuccess = true,
            Message = "PartnerFindingPost deleted successfully",
            Result = "PartnerFindingPost deleted successfully"
        });
    }

    // Method ToDTO cho PartnerFindingPost (có thể include members)
    public static PartnerFindingPostDTO ToDTO(PartnerFindingPost entity, List<PartnerFindingPostMember>? members = null)
    {
        return new PartnerFindingPostDTO
        {
            PartnerFindingPostId = entity.PartnerFindingPostId,
            CampusId = entity.CampusId,
            MajorId = entity.MajorId,
            Title = entity.Title,
            Description = entity.Description,
            Requirements = entity.Requirements,
            CreatedBy = entity.CreatedBy,
            Status = entity.Status,
            CreatedAt = entity.CreateAt,
            UpdatedAt = entity.UpdateAt,
            IsDeleted = entity.IsDelete,
            PartnerPostMembers = members?.Select(ToMemberDTO).ToList() ?? new List<PartnerPostMemberDTO>()
        };
    }

// Method ToDTO cho PartnerFindingPost (không có members) - để tương thích với code cũ
    public static PartnerFindingPostDTO ToDTO(PartnerFindingPost entity)
    {
        return new PartnerFindingPostDTO
        {
            PartnerFindingPostId = entity.PartnerFindingPostId,
            CampusId = entity.CampusId,
            MajorId = entity.MajorId,
            Title = entity.Title,
            Description = entity.Description,
            Requirements = entity.Requirements,
            CreatedBy = entity.CreatedBy,
            Status = entity.Status,
            CreatedAt = entity.CreateAt,
            UpdatedAt = entity.UpdateAt,
            IsDeleted = entity.IsDelete,
            PartnerPostMembers = new List<PartnerPostMemberDTO>()
        };
    }

// Method ToMemberDTO cho PartnerFindingPostMember -> PartnerPostMemberDTO
    public static PartnerPostMemberDTO ToMemberDTO(PartnerFindingPostMember entity)
    {
        return new PartnerPostMemberDTO
        {
            PartnerFindingPostMemberId = entity.PartnerFindingPostMemberId,
            PartnerFindingPostId = entity.PartnerFindingPostId,
            UserId = entity.UserId,
            Role = entity.Role,
            Status = entity.Status,
            CreatedAt = entity.CreateAt,
            UpdatedAt = entity.UpdateAt
        };
    }

// Method ToEntity cho PartnerFindingPostDTO -> PartnerFindingPost (giữ nguyên)
    public static PartnerFindingPost ToEntity(PartnerFindingPostDTO dto)
    {
        return new PartnerFindingPost
        {
            PartnerFindingPostId = dto.PartnerFindingPostId,
            CampusId = dto.CampusId,
            MajorId = dto.MajorId,
            Title = dto.Title,
            Description = dto.Description,
            Requirements = dto.Requirements,
            CreatedBy = dto.CreatedBy,
            Status = dto.Status,
            CreateAt = dto.CreatedAt,
            UpdateAt = dto.UpdatedAt,
            IsDelete = dto.IsDeleted
        };
    }

// Method ToMemberEntity cho PartnerPostMemberDTO -> PartnerFindingPostMember (giữ nguyên)
    public static PartnerFindingPostMember ToMemberEntity(PartnerPostMemberDTO dto)
    {
        return new PartnerFindingPostMember
        {
            PartnerFindingPostMemberId = dto.PartnerFindingPostMemberId,
            PartnerFindingPostId = dto.PartnerFindingPostId,
            UserId = dto.UserId,
            Role = dto.Role,
            Status = dto.Status,
            CreateAt = dto.CreatedAt,
            UpdateAt = dto.UpdatedAt
        };
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchPartnerFindingPosts(
        [FromQuery] string? requirements,
        [FromQuery] string? status,
        [FromQuery] long? createdBy,
        [FromQuery] bool? isDeleted = false)
    {
        _logger.LogInformation("Bắt đầu tìm kiếm PartnerFindingPosts với yêu cầu lọc.");

        try
        {
            var results =
                await _partnerFindingService.SearchPartnerFindingPostsAsync(requirements, status, createdBy, isDeleted);

            var dtos = results.Select(p => new PartnerFindingPostDTO
            {
                PartnerFindingPostId = p.PartnerFindingPostId,
                Title = p.Title,
                Description = p.Description,
                Requirements = p.Requirements,
                CreatedBy = p.CreatedBy,
                Status = p.Status,
                CreatedAt = p.CreateAt,
                UserFullName = p.CreatedByNavigation?.FullName ?? "User",
                UserProfilePicture = p.CreatedByNavigation?.ProfilePicture ?? "/img/avatar_main.jpg",
                UserEmail = p.CreatedByNavigation?.Email ?? "Email"

            }).ToList();

            return Ok(new ResponseDTO<List<PartnerFindingPostDTO>>
            {
                IsSuccess = true,
                Message = "Tìm kiếm thành công.",
                Result = dtos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm bài viết tìm bạn.");
            return StatusCode(500, new ResponseDTO<List<PartnerFindingPostDTO>>
            {
                IsSuccess = false,
                Message = "Lỗi nội bộ server.",
                Result = null
            });
        }
    }

    // Add this method to your PartnerFindingController in the API

    [HttpGet("statistics")]
    public async Task<ActionResult> GetStatistics()
    {
        try
        {
            _logger.LogInformation("Fetching partner finding statistics...");

            // Get all posts
            var allPosts = await _partnerFindingService.GetAllPartnerFindingPostsService();

            // Calculate this month's posts
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            var thisMonthPosts = allPosts.Where(p =>
                p.CreateAt.HasValue && p.CreateAt.Value.Month == currentMonth && p.CreateAt.Value.Year == currentYear);


            // Calculate monthly statistics for the last 6 months
            var monthlyStats = new List<MonthlyPostStatDTO>();
            for (var i = 5; i >= 0; i--)
            {
                var targetDate = DateTime.Now.AddMonths(-i);
                var monthPosts = allPosts.Where(p =>
                    p.CreateAt.HasValue && p.CreateAt.Value.Month == currentMonth &&
                    p.CreateAt.Value.Year == currentYear);
                ;

                monthlyStats.Add(new MonthlyPostStatDTO
                {
                    Month = targetDate.ToString("MMM yyyy"),
                    PostCount = monthPosts.Count(),
                    Year = targetDate.Year
                });
            }

            // Get top users by post count
            var topUsers = allPosts
                .GroupBy(p => p.CreatedBy)
                .Select(g => new UserPostStatDTO
                {
                    UserId = g.Key,
                    UserName = g.First().CreatedByNavigation?.FullName ?? "Unknown User",
                    UserEmail = g.First().CreatedByNavigation?.Email ?? "No email",
                    UserProfilePicture = g.First().CreatedByNavigation?.ProfilePicture ?? "/img/avatar_main.jpg",
                    PostCount = g.Count(),
                    TotalLikes = 0, // You'll need to implement this based on your like system
                    TotalComments = 0 // You'll need to implement this based on your comment system
                })
                .OrderByDescending(u => u.PostCount)
                .Take(10)
                .ToList();

            // Get popular posts (you'll need to implement likes/comments logic)
            var popularPosts = allPosts
                .OrderByDescending(p => p.CreateAt)
                .Take(5)
                .Select(p => new PopularPostDTO
                {
                    PostId = p.PartnerFindingPostId,
                    Title = p.Title,
                    AuthorName = p.CreatedByNavigation?.FullName ?? "Unknown User",
                    Likes = 0, // Implement based on your like system
                    Comments = 0, // Implement based on your comment system
                    CreatedAt = p.CreateAt ?? DateTime.UtcNow // fallback nếu null
                })
                .ToList();

            var statistics = new PartnerFindingStatisticsDTO
            {
                PartnerFindingPosts = allPosts.Select(p => new PartnerFindingPostDTO
                {
                    PartnerFindingPostId = p.PartnerFindingPostId,
                    Title = p.Title,
                    Description = p.Description,
                    Requirements = p.Requirements,
                    CreatedBy = p.CreatedBy,
                    Status = p.Status,
                    CreatedAt = p.CreateAt,
                    UpdatedAt = p.UpdateAt,
                    IsDeleted = p.IsDelete,
                    UserFullName = p.CreatedByNavigation?.FullName ?? "Unknown User",
                    UserProfilePicture = p.CreatedByNavigation?.ProfilePicture ?? "/img/avatar_main.jpg",
                    UserEmail = p.CreatedByNavigation?.Email ?? "No email"
                }).ToList(),
                PartnersThisMonthCount = thisMonthPosts.Count(),
                ReportedPostsCount = 0, // Implement based on your reporting system
                MonthlyStats = monthlyStats,
                TopUsers = topUsers,
                PopularPosts = popularPosts
            };

            _logger.LogInformation("Successfully retrieved partner finding statistics.");

            return Ok(new ResponseDTO<PartnerFindingStatisticsDTO>
            {
                IsSuccess = true,
                Result = statistics,
                Message = "Statistics retrieved successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve partner finding statistics.");
            return StatusCode(500, new ResponseDTO<PartnerFindingStatisticsDTO>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving statistics."
            });
        }
    }

    [HttpPut("admin/{partnerFindingId}")]
    public async Task<IActionResult> AdminUpdatePartnerFindingStatus(long partnerFindingId, [FromBody] EditAdminCommentDTO dto)
    {
        try
        {
            _logger.LogInformation("Received request to update PartnerFindingPost {PartnerFindingId} with IsDeleted: {IsDeleted}",
                partnerFindingId, dto.IsDeleted);

            var adminId = GetCurrentUserId();
            if (!adminId.HasValue)
            {
                _logger.LogWarning("Admin not authenticated for commPartnerFindingPostent update {PartnerFindingId}", partnerFindingId);
                return Unauthorized(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Admin not authenticated"
                });
            }

            var partnerFinding = new PartnerFindingPost
            {
                PartnerFindingPostId = dto.CommentId,
                IsDelete = dto.IsDeleted
            };

            var result = await _partnerFindingService.UpdatePartnerFindingPostAsAdminService(partnerFinding, (long)adminId);
            if (result == null)
            {
                _logger.LogWarning("PartnerFindingPost {PartnerFindingId} not found", partnerFindingId);
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "PartnerFindingPost not found"
                });
            }

            _logger.LogInformation("Successfully updated partnerFinding {PartnerFindingId}", partnerFindingId);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = "PartnerFindingPost status updated successfully",
                Result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating PartnerFindingPost {PartnerFindingId}", partnerFindingId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }
}