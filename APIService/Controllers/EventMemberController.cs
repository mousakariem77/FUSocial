using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventMemberController : ControllerBase
{
    private readonly IEventMemberService _eventMemberService;
    private readonly IEventService _eventService;
    private readonly FileService _fileService;
    private readonly ILogger<EventController> _logger;
    private readonly TokenService _tokenService;


    public EventMemberController(ILogger<EventController> logger, IEventService eventService,
        IEventMemberService eventMemberService, FileService fileService,
        TokenService tokenService)
    {
        _eventService = eventService;
        _eventMemberService = eventMemberService;
        _logger = logger;
        _fileService = fileService;
        _tokenService = tokenService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllEventMembers()
    {
        try
        {
            _logger.LogInformation("Fetching all event members...");
            var eventMembers = await _eventMemberService.GetListEventMemberService();

            var eventMemberDTOs = eventMembers.Select(em => new EventMemberDTO
            {
                EventMemberId = em.EventMemberId,
                EventId = em.EventId,
                UserId = em.UserId,
                Role = em.Role,
                Status = em.Status,
                CreateAt = em.CreateAt,
                UpdateAt = em.UpdateAt,
                IsDelete = em.IsDelete
            }).ToList();

            _logger.LogInformation("Successfully retrieved all event members.");
            return Ok(new ResponseDTO<List<EventMemberDTO>>
            {
                IsSuccess = true,
                Result = eventMemberDTOs,
                Message = "Successfully retrieved event member list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve event member list.");
            return BadRequest(new ResponseDTO<List<EventMemberDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the event member list."
            });
        }
    }
}