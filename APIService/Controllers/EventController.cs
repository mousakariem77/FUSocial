using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventController : ControllerBase
{
    private readonly IEventMemberService _eventMemberService;
    private readonly IEventService _eventService;
    private readonly FileService _fileService;
    private readonly ILogger<EventController> _logger;
    private readonly TokenService _tokenService;


    public EventController(ILogger<EventController> logger, IEventService eventService,
        IEventMemberService eventMemberService, FileService fileService,
        TokenService tokenService)
    {
        _eventService = eventService;
        _eventMemberService = eventMemberService;
        _logger = logger;
        _fileService = fileService;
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

    [HttpGet]
    public async Task<ActionResult> GetAll()
    {
        var events = await _eventService.GetAllEventsService();
        var dtos = events.Select(ToDTO).ToList();
        return Ok(new ResponseDTO<List<EventDTO>>
        {
            Result = dtos,
            IsSuccess = true,
            Message = "Success"
        });
    }


    [HttpGet("user/all")]
    public async Task<ActionResult> GetAllForUser()
    {
        try
        {
            var events = await _eventService.GetAllEventsForUserService();
            var dtos = events.Select(ToDTO).ToList();
            return Ok(new ResponseDTO<List<EventDTO>>
            {
                Result = dtos,
                IsSuccess = true,
                Message = "Success"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving events for users");
            return BadRequest(new ResponseDTO<List<EventDTO>>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllEventsPagination(string? status = null, int page = 1, int limit = 10)
    {
        try
        {
            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var events = await _eventService.GetEventsWithPaginationByStatusService(status, offset, limit);
            var eventDTOs = events.Select(ToDTO).ToList();
            var totalItems = await _eventService.GetTotalEventsCountByStatusService(status);
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            return Ok(new ResponseDTO<List<EventDTO>>
            {
                IsSuccess = true,
                Result = eventDTOs,
                Message = "Successfully retrieved event list.",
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
            _logger.LogError(ex, "Failed to retrieve event list with pagination.");
            return BadRequest(new ResponseDTO<List<EventDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the event list."
            });
        }
    }


    [HttpGet("{id}")]
    public async Task<ActionResult> GetById(long id)
    {
        try
        {
            var eventObj = await _eventService.GetEventByIdService(id);
            var eventDto = ToDTO(eventObj);

            var members = await _eventMemberService.GetEventMembersService(id);
            eventDto.ParticipantCount = members.Count;
            eventDto.Participants = members.Select(ToEventMemberDTO).ToList();

            return Ok(new ResponseDTO<EventDTO>
            {
                Result = eventDto,
                IsSuccess = true,
                Message = "Success"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event with ID {EventId}", id);
            return BadRequest(new ResponseDTO<EventDTO>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }


    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult> Create([FromForm] EventDTO dto)
    {
        if (dto == null)
            return BadRequest(new ResponseDTO<EventDTO>
            {
                Result = null,
                Message = "Invalid client request!",
                IsSuccess = false
            });

        try
        {
            var currentUserId = GetTokenFromHeader();
            if (!currentUserId.HasValue)
                return Unauthorized(new ResponseDTO<EventDTO>
                {
                    Result = null,
                    Message = "User not authenticated!",
                    IsSuccess = false
                });

            var img = await _fileService.UploadImageAsync(dto.File);
            dto.MediaUrl = img;

            var entity = ToEntity(dto);

            entity.UserId = currentUserId.Value;
            entity.CreateBy = currentUserId.Value;
            entity.UpdateBy = currentUserId.Value;
            entity.Status = "Approved";
            entity.IsActive = true;

            var created = await _eventService.CreateEventService(entity);

            if (created != null && created.EventId > 0)
                try
                {
                    var userEventMember = new EventMember
                    {
                        UserId = currentUserId.Value,
                        EventId = created.EventId,
                        Role = "Owner",
                        Status = "Confirmed",
                        MemberType = "User",
                        CreateAt = DateTime.UtcNow,
                        UpdateAt = DateTime.UtcNow,
                        IsDelete = false
                    };

                    await _eventMemberService.RegisterEventService(userEventMember);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to auto-register user as owner for event {EventId}", created.EventId);
                }

            return Ok(new ResponseDTO<EventDTO>
            {
                Result = ToDTO(created),
                IsSuccess = true,
                Message = "Event created successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating event");
            return BadRequest(new ResponseDTO<EventDTO>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }


    [HttpPut("{id}")]
    public async Task<ActionResult> Update(long id, [FromBody] EventDTO dto)
    {
        if (id != dto.EventId)
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Event ID mismatch",
                Result = null
            });

        var entity = ToEntity(dto);
        var updated = await _eventService.UpdateEventService(entity);
        return Ok(new ResponseDTO<EventDTO>
        {
            Result = ToDTO(updated),
            IsSuccess = true,
            Message = "Event updated successfully"
        });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(long id)
    {
        await _eventService.DeleteEventService(id);
        return Ok(new ResponseDTO<string>
        {
            IsSuccess = true,
            Message = "Event deleted successfully",
            Result = "Event deleted successfully"
        });
    }


    [HttpPost("admin/create")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult> CreateByAdmin([FromForm] EventDTO dto)
    {
        if (dto == null)
            return BadRequest(new ResponseDTO<EventDTO>
            {
                Result = null,
                Message = "Invalid client request!",
                IsSuccess = false
            });

        try
        {
            var currentAdminId = GetTokenFromHeader();
            if (!currentAdminId.HasValue)
                return Unauthorized(new ResponseDTO<EventDTO>
                {
                    Result = null,
                    Message = "Admin not authenticated!",
                    IsSuccess = false
                });

            var img = await _fileService.UploadImageAsync(dto.File);
            dto.MediaUrl = img;

            var entity = ToEntity(dto);

            entity.UserId = null;
            entity.CreateByAdminId = currentAdminId.Value;
            entity.UpdateByAdminId = currentAdminId.Value;
            entity.Status = "Approved";
            entity.IsActive = true;

            var created = await _eventService.CreateEventService(entity);

            if (created != null && created.EventId > 0)
                try
                {
                    var adminEventMember = new EventMember
                    {
                        AdminId = currentAdminId.Value,
                        EventId = created.EventId,
                        Role = "Owner",
                        Status = "Confirmed",
                        MemberType = "Admin",
                        CreateAt = DateTime.UtcNow,
                        UpdateAt = DateTime.UtcNow,
                        IsDelete = false
                    };

                    await _eventMemberService.RegisterEventService(adminEventMember);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to auto-register admin as owner for event {EventId}", created.EventId);
                }

            return Ok(new ResponseDTO<EventDTO>
            {
                Result = ToDTO(created),
                IsSuccess = true,
                Message = "Event created successfully by admin"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating admin event");
            return BadRequest(new ResponseDTO<EventDTO>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }


    [HttpPost("register")]
    public async Task<ActionResult> RegisterEvent([FromBody] RegisterEventRequest request)
    {
        var currentUserId = GetTokenFromHeader();
        if (!currentUserId.HasValue)
            return Unauthorized(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "User not authenticated",
                Result = null
            });

        try
        {
            var existingRegistration =
                await _eventMemberService.GetEventMemberService(currentUserId.Value, request.EventId);
            if (existingRegistration != null)
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "You are already registered for this event",
                    Result = null
                });

            var eventMember = new EventMember
            {
                UserId = currentUserId.Value,
                EventId = request.EventId,
                Role = "Participant",
                Status = "Confirmed",
                MemberType = "User",
                CreateAt = DateTime.UtcNow,
                UpdateAt = DateTime.UtcNow,
                IsDelete = false
            };

            var result = await _eventMemberService.RegisterEventService(eventMember);

            var response = new
            {
                result.EventMemberId,
                result.UserId,
                result.EventId,
                result.Role,
                result.Status,
                result.MemberType,
                RegisteredAt = result.CreateAt
            };

            return Ok(new ResponseDTO<object>
            {
                Result = response,
                IsSuccess = true,
                Message = "Successfully registered for event"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RegisterEvent API for event {EventId}", request.EventId);
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = $"Registration failed: {ex.Message}",
                Result = null
            });
        }
    }

    [HttpGet("{eventId}/members")]
    public async Task<ActionResult> GetEventMembers(long eventId)
    {
        try
        {
            var members = await _eventMemberService.GetEventMembersService(eventId);

            var response = new
            {
                TotalMembers = members.Count,
                Members = members.Select(m => new
                {
                    m.EventMemberId,
                    m.UserId,
                    m.AdminId,
                    m.EventId,
                    Role = m.Role ?? "Member",
                    Status = m.Status ?? "Confirmed",
                    RegisteredAt = m.CreateAt ?? DateTime.UtcNow,

                    UserName = m.UserId.HasValue
                        ? m.User?.FullName ?? m.User?.Username ?? "Unknown User"
                        : m.Admin?.FullName ?? m.Admin?.Username ?? "Admin",

                    Email = m.UserId.HasValue ? m.User?.Email ?? "" : m.Admin?.Email ?? "",

                    Avatar = m.UserId.HasValue
                        ? m.User?.ProfilePicture ?? "/img/avatar.jpg"
                        : m.Admin?.ProfilePicture ?? "/img/admin-avatar.jpg",
                    MemberType = m.MemberType ?? "User",
                    IsAdmin = m.MemberType == "Admin"
                }).ToList()
            };

            return Ok(new ResponseDTO<object>
            {
                Result = response,
                IsSuccess = true,
                Message = "Event members retrieved successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event members for event {EventId}", eventId);
            return BadRequest(new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = new { TotalMembers = 0, Members = new List<object>() }
            });
        }
    }

    [HttpGet("check-registration/{eventId}")]
    public async Task<ActionResult> CheckRegistration(long eventId)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (!userId.HasValue)
                return Unauthorized(new ResponseDTO<bool>
                {
                    Result = false,
                    IsSuccess = false,
                    Message = "User not authenticated"
                });

            var isRegistered = await _eventMemberService.IsUserRegisteredService(userId.Value, eventId);

            return Ok(new ResponseDTO<bool>
            {
                Result = isRegistered,
                IsSuccess = true,
                Message = "Registration status checked successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking registration status for event {EventId}", eventId);
            return BadRequest(new ResponseDTO<bool>
            {
                IsSuccess = false,
                Message = $"Error checking registration status: {ex.Message}",
                Result = false
            });
        }
    }


    [HttpPost("proposal")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult> CreateProposal([FromForm] EventProposalDTO dto)
    {
        var currentUserId = GetTokenFromHeader();
        if (!currentUserId.HasValue)
            return Unauthorized(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "User not authenticated",
                Result = null
            });

        try
        {
            var img = await _fileService.UploadImageAsync(dto.File);

            var entity = new Event
            {
                UserId = currentUserId.Value,
                Name = dto.Name,
                Type = dto.Type,
                Description = dto.Description,
                Location = dto.Location,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                MediaUrl = img,
                CreateBy = currentUserId.Value,
                UpdateBy = currentUserId.Value,
                Status = "Pending",
                IsActive = false
            };

            var created = await _eventService.CreateEventService(entity);

            if (created != null && created.EventId > 0)
                try
                {
                    var userEventMember = new EventMember
                    {
                        UserId = currentUserId.Value,
                        EventId = created.EventId,
                        Role = "Owner",
                        Status = "Confirmed",
                        MemberType = "User",
                        CreateAt = DateTime.UtcNow,
                        UpdateAt = DateTime.UtcNow,
                        IsDelete = false
                    };

                    await _eventMemberService.RegisterEventService(userEventMember);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to auto-register user as owner for proposal {EventId}",
                        created.EventId);
                }

            return Ok(new ResponseDTO<EventDTO>
            {
                Result = ToDTO(created),
                IsSuccess = true,
                Message = "Event proposal submitted successfully. Waiting for admin approval."
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    [HttpPost("approve/{id}")]
    public async Task<ActionResult> ApproveEvent(long id)
    {
        try
        {
            var approved = await _eventService.ApproveEventService(id);
            return Ok(new ResponseDTO<EventDTO>
            {
                Result = ToDTO(approved),
                IsSuccess = true,
                Message = "Event approved successfully"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    [HttpPost("reject/{id}")]
    public async Task<ActionResult> RejectEvent(long id)
    {
        try
        {
            var rejected = await _eventService.RejectEventService(id);
            return Ok(new ResponseDTO<EventDTO>
            {
                Result = ToDTO(rejected),
                IsSuccess = true,
                Message = "Event rejected"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }


    public static EventDTO ToDTO(Event entity)
    {
        return new EventDTO
        {
            EventId = entity.EventId,
            UserId = entity.UserId,
            Name = entity.Name,
            Type = entity.Type,
            Description = entity.Description,
            Location = entity.Location,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            MediaUrl = entity.MediaUrl,
            CreateAt = entity.CreateAt,
            CreateBy = entity.CreateBy,
            UpdateAt = entity.UpdateAt,
            UpdateBy = entity.UpdateBy,
            Status = entity.Status,
            IsDelete = entity.IsDelete,
            IsActive = entity.IsActive,

            CreatorFullName = entity.User?.FullName ?? entity.CreateByAdmin?.FullName ?? "Unknown Creator",
            CreatorUsername = entity.User?.Username ?? entity.CreateByAdmin?.Username ?? "unknown",
            CreatorEmail = entity.User?.Email ?? entity.CreateByAdmin?.Email ?? "",

            CreatorAvatar = entity.CreateByAdminId.HasValue
                ? entity.CreateByAdmin?.ProfilePicture ?? "/img/admin-avatar.jpg"
                : entity.User?.ProfilePicture ?? "/img/avatar.jpg",
            IsCreatedByAdmin = entity.CreateByAdminId.HasValue,
            CreateByAdminId = entity.CreateByAdminId
        };
    }

    public static Event ToEntity(EventDTO dto)
    {
        return new Event
        {
            EventId = dto.EventId,
            UserId = dto.UserId,
            Name = dto.Name,
            Type = dto.Type,
            Description = dto.Description,
            Location = dto.Location,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            MediaUrl = dto.MediaUrl,
            CreateAt = dto.CreateAt,
            CreateBy = dto.CreateBy,
            UpdateAt = dto.UpdateAt,
            UpdateBy = dto.UpdateBy,
            Status = dto.Status,
            IsDelete = dto.IsDelete,
            IsActive = dto.IsActive,

            CreateByAdminId = dto.CreateByAdminId
        };
    }

    public static EventMemberDTO ToEventMemberDTO(EventMember entity)
    {
        return new EventMemberDTO
        {
            EventMemberId = entity.EventMemberId,
            UserId = entity.UserId,
            AdminId = entity.AdminId,
            EventId = entity.EventId,
            Role = entity.Role,
            Status = entity.Status,
            MemberType = entity.MemberType,
            CreateAt = entity.CreateAt,
            UpdateAt = entity.UpdateAt,
            IsDelete = entity.IsDelete,

            UserName = entity.UserId.HasValue
                ? entity.User?.FullName ?? entity.User?.Username ?? "Unknown User"
                : entity.Admin?.FullName ?? entity.Admin?.Username ?? "Admin",
            EventName = entity.Event?.Name ?? "Unknown Event",
            UserEmail = entity.UserId.HasValue ? entity.User?.Email ?? "" : entity.Admin?.Email ?? "",

            UserAvatar = entity.UserId.HasValue
                ? entity.User?.ProfilePicture
                : entity.Admin?.ProfilePicture ?? "/img/admin-avatar.jpg",

            IsAdmin = entity.MemberType == "Admin"
        };
    }

    [HttpGet("search")]
    public async Task<ActionResult> SearchEvents(
    [FromQuery] string? titleKeyword,
    [FromQuery] string? eventType,
    [FromQuery] string? location,
    [FromQuery] bool? isActive = null,
    [FromQuery] string? status = null,
    [FromQuery] bool? isDeleted = false)
    {
        try
        {
            _logger.LogInformation("Searching events with filters: title={Title}, type={Type}, location={Location}, active={IsActive}, status={Status}, deleted={IsDeleted}",
                titleKeyword, eventType, location, isActive, status, isDeleted);

            var events = await _eventService.SearchEventsService(titleKeyword, eventType, location, isActive, status, isDeleted);

            var dtos = events.Select(ToDTO).ToList();

            return Ok(new ResponseDTO<List<EventDTO>>
            {
                Result = dtos,
                IsSuccess = true,
                Message = "Search successful."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching events");
            return StatusCode(500, new ResponseDTO<List<EventDTO>>
            {
                Result = null,
                IsSuccess = false,
                Message = "An error occurred while searching events."
            });
        }
    }

}