using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

[Route("api/[controller]")]
[ApiController]
public class GroupMemberController : ControllerBase
{
    private readonly IGroupMemberService _groupMemberService;
    private readonly ILogger<GroupMemberController> _logger;
    private readonly TokenService _tokenService;

    public GroupMemberController(IGroupMemberService groupMemberService, ILogger<GroupMemberController> logger,
        TokenService tokenService)
    {
        _groupMemberService = groupMemberService;
        _logger = logger;
        _tokenService = tokenService;
    }

    private int? GetTokenFromHeader()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            var currentUserId = _tokenService.GetIdFromToken(token);
            return currentUserId;
        }

        return null;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateGroupMember(GroupMemberDTO groupMember,
        [FromQuery] string privacyLevel = "public")
    {
        if (groupMember == null)
        {
            _logger.LogWarning("Invalid group member data.");
            return BadRequest(new ResponseDTO<GroupMemberDTO>
            {
                IsSuccess = false,
                Message = "Invalid group member data.",
                Result = null
            });
        }

        try
        {
            // Determine status based on privacy level
            var status = privacyLevel.ToLower() == "secret" ? "pending" : "approved";

            var newGroupMember = await _groupMemberService.CreateGroupMemberService(
                groupMember.GroupId,
                groupMember.UserId,
                status);

            var resultDTO = MapToDTO(newGroupMember);

            var message = status == "pending"
                ? "Join request submitted successfully. Waiting for admin approval."
                : "Member added successfully.";

            _logger.LogInformation($"Group member created successfully. Status: {newGroupMember.Status}");

            return Ok(new ResponseDTO<GroupMemberDTO>
            {
                Result = resultDTO,
                IsSuccess = true,
                Message = message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error creating group member: {ex.Message}");
            return StatusCode(500, new ResponseDTO<GroupMemberDTO>
            {
                Result = null,
                IsSuccess = false,
                Message = $"Error when processing join request: {ex.Message}"
            });
        }
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> LeaveGroup([FromQuery] int groupId, [FromQuery] int userId)
    {
        if (groupId <= 0 || userId <= 0)
        {
            _logger.LogWarning("Invalid group ID or user ID.");
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Invalid group ID or user ID.",
                Result = null
            });
        }

        try
        {
            await _groupMemberService.DeleteGroupMemberService(groupId, userId);

            _logger.LogInformation("User {UserId} successfully left group {GroupId}", userId, groupId);

            return Ok(new ResponseDTO<string>
            {
                Result = "Member successfully left the group.",
                IsSuccess = true,
                Message = "Member has left the group successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Member not found when trying to leave group: {UserId} from {GroupId}", userId,
                groupId);
            return NotFound(new ResponseDTO<string>
            {
                Result = null,
                IsSuccess = false,
                Message = "You are not a member of this group."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when user {UserId} leaves group {GroupId}: {Message}", userId, groupId,
                ex.Message);
            return StatusCode(500, new ResponseDTO<string>
            {
                Result = null,
                IsSuccess = false,
                Message = $"Error when member leaves the group: {ex.Message}"
            });
        }
    }

    [HttpGet("list-member/{groupId}")]
    public async Task<IActionResult> ListMembersById(int groupId)
    {
        if (groupId <= 0)
        {
            _logger.LogWarning("Invalid GroupId.");
            return BadRequest(new ResponseDTO<List<GroupMemberDTO>>
            {
                Result = null,
                IsSuccess = false,
                Message = "Invalid GroupId."
            });
        }

        try
        {
            _logger.LogInformation($"Fetching members of group with GroupId: {groupId}");
            var members = await _groupMemberService.GetListGroupMemberByGroupIdService(groupId);
            var membersDTO = members.Select(MapToDTO).ToList();

            _logger.LogInformation("Successfully fetched group members.");
            return Ok(new ResponseDTO<List<GroupMemberDTO>>
            {
                Result = membersDTO,
                IsSuccess = true,
                Message = "Successfully fetched the list of members."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching list of members: {ex.Message}");
            return StatusCode(500, new ResponseDTO<List<GroupMemberDTO>>
            {
                Result = null,
                IsSuccess = false,
                Message = $"Error when fetching list of members: {ex.Message}"
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ListMembers()
    {
        try
        {
            _logger.LogInformation("Fetching members of group");
            var members = await _groupMemberService.GetListGroupMemberService();
            var membersDTO = members.Select(MapToDTO).ToList();

            _logger.LogInformation("Successfully fetched group members.");
            return Ok(new ResponseDTO<List<GroupMemberDTO>>
            {
                Result = membersDTO,
                IsSuccess = true,
                Message = "Successfully fetched the list of members."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching list of members: {ex.Message}");
            return StatusCode(500, new ResponseDTO<List<GroupMemberDTO>>
            {
                Result = null,
                IsSuccess = false,
                Message = $"Error when fetching list of members: {ex.Message}"
            });
        }
    }

    [HttpPut("change-role/{groupId}/{userId}/{isAdmin}")]
    public async Task<IActionResult> ChangeRole(int groupId, int userId, bool isAdmin)
    {
        if (groupId <= 0 || userId <= 0)
        {
            _logger.LogWarning("Invalid GroupId or UserId.");
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                IsSuccess = false,
                Message = "Invalid GroupId or UserId."
            });
        }

        try
        {
            _logger.LogInformation($"Changing role for UserId: {userId} in GroupId: {groupId} to Admin: {isAdmin}");
            await _groupMemberService.ChangeRoleService(groupId, userId, isAdmin);
            _logger.LogInformation($"Role for UserId: {userId} in GroupId: {groupId} changed successfully.");
            return Ok(new ResponseDTO<string>
            {
                Result = "Role changed successfully.",
                IsSuccess = true,
                Message = "Role changed successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error changing role for user: {ex.Message}");
            return StatusCode(500, new ResponseDTO<string>
            {
                Result = null,
                IsSuccess = false,
                Message = $"Error when changing role: {ex.Message}"
            });
        }
    }

    // ✅ FIXED: Updated approve endpoint with better error handling and logging
    [HttpPost("approve")]
    public async Task<IActionResult> ApproveJoinRequest([FromBody] ApproveRequestDTO request)
    {
        try
        {
            // Validate input
            if (request == null || request.GroupId <= 0 || request.UserId <= 0)
            {
                _logger.LogWarning("Invalid approve request data: GroupId={GroupId}, UserId={UserId}",
                    request?.GroupId, request?.UserId);
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Invalid request data.",
                    Result = null
                });
            }


            var success = await _groupMemberService.ApproveJoinRequestService(request.GroupId, request.UserId);

            if (!success)
            {
                _logger.LogWarning("Join request not found: GroupId={GroupId}, UserId={UserId}",
                    request.GroupId, request.UserId);
                return NotFound(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Join request not found.",
                    Result = null
                });
            }

            _logger.LogInformation("Successfully approved join request: GroupId={GroupId}, UserId={UserId}",
                request.GroupId, request.UserId);

            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Join request approved successfully.",
                Result = "approved"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving join request: GroupId={GroupId}, UserId={UserId}",
                request?.GroupId, request?.UserId);
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Error approving join request: " + ex.Message,
                Result = null
            });
        }
    }

    // ✅ FIXED: Updated reject endpoint with better error handling and logging
    [HttpPost("reject")]
    public async Task<IActionResult> RejectJoinRequest([FromBody] ApproveRequestDTO request)
    {
        try
        {
            // Validate input
            if (request == null || request.GroupId <= 0 || request.UserId <= 0)
            {
                _logger.LogWarning("Invalid reject request data: GroupId={GroupId}, UserId={UserId}",
                    request?.GroupId, request?.UserId);
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Invalid request data.",
                    Result = null
                });
            }


            var success = await _groupMemberService.RejectJoinRequestService(request.GroupId, request.UserId);

            if (!success)
            {
                _logger.LogWarning("Join request not found: GroupId={GroupId}, UserId={UserId}",
                    request.GroupId, request.UserId);
                return NotFound(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Join request not found.",
                    Result = null
                });
            }

            _logger.LogInformation("Successfully rejected join request: GroupId={GroupId}, UserId={UserId}",
                request.GroupId, request.UserId);

            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Join request rejected successfully.",
                Result = "rejected"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting join request: GroupId={GroupId}, UserId={UserId}",
                request?.GroupId, request?.UserId);
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Error rejecting join request: " + ex.Message,
                Result = null
            });
        }
    }

    [HttpGet("pending/{groupId}")]
    public async Task<IActionResult> GetPendingRequests(long groupId)
    {
        try
        {
            if (groupId <= 0)
            {
                _logger.LogWarning("Invalid GroupId for pending requests: {GroupId}", groupId);
                return BadRequest(new ResponseDTO<List<GroupMemberDTO>>
                {
                    IsSuccess = false,
                    Message = "Invalid group ID.",
                    Result = null
                });
            }

            var pendingRequests = await _groupMemberService.GetPendingRequestsService(groupId);

            var pendingDTOs = pendingRequests.Select(pr => new GroupMemberDTO
            {
                GroupMemberId = pr.GroupMemberId,
                GroupId = pr.GroupId,
                UserId = pr.UserId,
                Status = pr.Status,
                CreatedAt = pr.CreatedAt,
                RequestedAt = pr.CreatedAt,
                UserFullName = pr.User?.FullName ?? "Unknown User",
                UserEmail = pr.User?.Email ?? "",
                UserProfilePicture = pr.User?.ProfilePicture ?? "/img/avatar.jpg"
            }).ToList();

            _logger.LogInformation("Successfully retrieved {Count} pending requests for group {GroupId}",
                pendingDTOs.Count, groupId);

            return Ok(new ResponseDTO<List<GroupMemberDTO>>
            {
                IsSuccess = true,
                Result = pendingDTOs,
                Message = "Pending requests retrieved successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending requests for group {GroupId}", groupId);
            return StatusCode(500, new ResponseDTO<List<GroupMemberDTO>>
            {
                IsSuccess = false,
                Message = "Error retrieving pending requests: " + ex.Message,
                Result = null
            });
        }
    }

    [HttpGet("approved/{groupId}")]
    public async Task<IActionResult> GetApprovedMembers(long groupId)
    {
        try
        {
            var approvedMembers = await _groupMemberService.GetApprovedMembersService(groupId);
            var approvedDTOs = approvedMembers.Select(member => new GroupMemberDTO
            {
                GroupMemberId = member.GroupMemberId,
                GroupId = member.GroupId,
                UserId = member.UserId,
                Status = member.Status,
                Role = member.Role,
                JoinedAt = member.JoinedAt,
                IsActive = member.IsActive,
                CreatedAt = member.CreatedAt,
                UpdatedAt = member.UpdatedAt,
                // Map thông tin User
                UserFullName = member.User?.FullName ?? "Unknown User",
                UserEmail = member.User?.Email ?? "",
                UserProfilePicture = member.User?.ProfilePicture ?? "/img/avatar.jpg"
            }).ToList();

            return Ok(new ResponseDTO<List<GroupMemberDTO>>
            {
                IsSuccess = true,
                Result = approvedDTOs,
                Message = "Approved members retrieved successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting approved members");
            return StatusCode(500, new ResponseDTO<List<GroupMemberDTO>>
            {
                IsSuccess = false,
                Message = "Error retrieving approved members.",
                Result = null
            });
        }
    }

    private static GroupMemberDTO MapToDTO(GroupMember groupMember)
    {
        return new GroupMemberDTO
        {
            GroupMemberId = groupMember.GroupMemberId,
            GroupId = groupMember.GroupId,
            UserId = groupMember.UserId,
            JoinedAt = groupMember.JoinedAt,
            Role = groupMember.Role,
            Status = groupMember.Status,
            IsActive = groupMember.IsActive,
            CreatedAt = groupMember.CreatedAt,
            UpdatedAt = groupMember.UpdatedAt,
            UpdatedBy = groupMember.UpdatedBy,
            DeletedBy = groupMember.DeletedBy,
            IsDeleted = groupMember.IsDeleted
        };
    }
}