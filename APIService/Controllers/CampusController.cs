using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

[Route("api/[controller]")]
[ApiController]
public class CampusController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ICampusService _campusService;
    private readonly ILogger<CampusController> _logger;
    private readonly TokenService _tokenService;

    public CampusController(IAdminService adminService, ICampusService campusService, TokenService tokenService,
        ILogger<CampusController> logger)
    {
        _campusService = campusService;
        _tokenService = tokenService;
        _logger = logger;
        _adminService = adminService;
    }

    private int? GetTokenFromHeader()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            return _tokenService.GetIdFromToken(token);
        }

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllCampuses()
    {
        try
        {
            _logger.LogInformation("Fetching all campuses...");
            var campuses = await _campusService.GetAllCampusesService();

            var campusDTOs = campuses.Select(campus => new CampusDTO
            {
                CampusId = campus.CampusId,
                CampusName = campus.CampusName,
                Address = campus.Address,
                CreatedBy = campus.CreatedBy,
                CreatedAt = campus.CreatedAt,
                UpdatedAt = campus.UpdatedAt,
                UpdatedBy = campus.UpdatedBy,
                DeletedBy = campus.DeletedBy,
                IsDeleted = campus.IsDeleted
            }).ToList();

            _logger.LogInformation("Successfully retrieved all campuses.");
            return Ok(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = true,
                Result = campusDTOs,
                Message = "Successfully retrieved campus list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve campus list.");
            return BadRequest(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the campus list."
            });
        }
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllCampusesPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching campuses with pagination...");

            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var campuses = await _campusService.GetCampusesWithPaginationService(offset, limit);
            var campusDTOs = new List<CampusDTO>();
            foreach (var campus in campuses)
            {
                var campusDTO = new CampusDTO
                {
                    CampusId = campus.CampusId,
                    CampusName = campus.CampusName,
                    Address = campus.Address,
                    CreatedBy = campus.CreatedBy,
                    CreatedAt = campus.CreatedAt,
                    UpdatedAt = campus.UpdatedAt,
                    UpdatedBy = campus.UpdatedBy,
                    DeletedBy = campus.DeletedBy,
                    IsDeleted = campus.IsDeleted,

                    // Đổi từ Admin object sang string (FullName)
                    CreatedByName = campus.CreatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(campus.CreatedBy.Value))?.FullName
                        : null,

                    UpdatedByName = campus.UpdatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(campus.UpdatedBy.Value))?.FullName
                        : null,

                    DeletedByName = campus.DeletedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(campus.DeletedBy.Value))?.FullName
                        : null
                };

                campusDTOs.Add(campusDTO);
            }

            var totalItems = await _campusService.GetTotalCampusesCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved campuses with pagination.");

            return Ok(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = true,
                Result = campusDTOs,
                Message = "Successfully retrieved campus list.",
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
            _logger.LogError(ex, "Failed to retrieve campus list with pagination.");
            return BadRequest(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the campus list."
            });
        }
    }

    [HttpGet("{campusId}")]
    public async Task<IActionResult> GetCampusById(long campusId)
    {
        try
        {
            if (campusId <= 0)
            {
                _logger.LogWarning("Invalid campus ID: {CampusId}", campusId);
                return BadRequest(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid campus ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Fetching campus with ID: {CampusId}", campusId);
            var campus = await _campusService.GetCampusByIdService(campusId);

            _logger.LogInformation("Successfully retrieved campus with ID: {CampusId}", campusId);
            return Ok(new ResponseDTO<CampusDTO>
            {
                IsSuccess = true,
                Result = new CampusDTO
                {
                    CampusId = campus.CampusId,
                    CampusName = campus.CampusName,
                    Address = campus.Address,
                    CreatedBy = campus.CreatedBy,
                    CreatedAt = campus.CreatedAt,
                    UpdatedAt = campus.UpdatedAt,
                    UpdatedBy = campus.UpdatedBy,
                    DeletedBy = campus.DeletedBy,
                    IsDeleted = campus.IsDeleted
                },
                Message = "Successfully retrieved campus information."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Campus not found with ID: {CampusId}", campusId);
            return BadRequest(new ResponseDTO<CampusDTO>
            {
                IsSuccess = false,
                Message = "Campus not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving campus information.");
            return BadRequest(new ResponseDTO<CampusDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving campus information.",
                Result = null
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateCampus(CampusDTO campusDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to create campus.");
                return Unauthorized(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            if (campusDto == null)
            {
                _logger.LogWarning("Received null campus data.");
                return BadRequest(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid campus data.",
                    Result = null
                });
            }

            var existingCampus = await _campusService.GetCampusByNameService(campusDto.CampusName);
            if (existingCampus != null)
            {
                _logger.LogWarning("Campus {Name} already exists.", campusDto.CampusName);
                return BadRequest(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Campus already exists.",
                    Result = null
                });
            }

            _logger.LogInformation("Creating new campus: {Name} by userId: {UserId}", campusDto.CampusName, userId);

            var campus = new Campus
            {
                CampusId = campusDto.CampusId,
                CampusName = campusDto.CampusName,
                Address = campusDto.Address,
                CreatedBy = campusDto.CreatedBy,
                CreatedAt = DateTime.Now
            };

            await _campusService.CreateCampusService(campus);

            _logger.LogInformation("Campus created successfully with ID: {CampusId}", campus.CampusId);
            return Ok(new ResponseDTO<CampusDTO>
            {
                IsSuccess = true,
                Message = "Campus created successfully.",
                Result = campusDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the campus.");
            return BadRequest(new ResponseDTO<CampusDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while creating the campus.",
                Result = null
            });
        }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateCampus(CampusDTO campusDto)
    {
        try
        {
            var userId = GetTokenFromHeader();
            Console.WriteLine("==============: " + userId);

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to update campus.");
                return Unauthorized(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Updating campus with ID: {CampusId}", campusDto.CampusId);

            var existingCampus = await _campusService.GetCampusByIdService(campusDto.CampusId);
            if (existingCampus == null)
            {
                _logger.LogWarning("Campus not found with ID: {CampusId}", campusDto.CampusId);
                return NotFound(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Campus not found with the provided ID.",
                    Result = null
                });
            }

            var conflictCampus = await _campusService.GetCampusByNameService(campusDto.CampusName);
            if (conflictCampus != null && conflictCampus.CampusId != campusDto.CampusId)
            {
                _logger.LogWarning("Another campus with the name '{Name}' already exists.", campusDto.CampusName);
                return Conflict(new ResponseDTO<CampusDTO>
                {
                    IsSuccess = false,
                    Message = "Another campus with the same name already exists.",
                    Result = null
                });
            }

            existingCampus.CampusName = campusDto.CampusName;
            existingCampus.Address = campusDto.Address;
            existingCampus.UpdatedBy = userId.Value;
            existingCampus.DeletedBy = campusDto.DeletedBy;
            existingCampus.IsDeleted = campusDto.IsDeleted;
            existingCampus.UpdatedAt = DateTime.Now;

            await _campusService.UpdateCampusService(existingCampus);

            _logger.LogInformation("Campus updated successfully with ID: {CampusId}", campusDto.CampusId);
            return Ok(new ResponseDTO<CampusDTO>
            {
                IsSuccess = true,
                Message = "Campus updated successfully.",
                Result = campusDto
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Campus not found with ID: {CampusId}", campusDto.CampusId);
            return BadRequest(new ResponseDTO<CampusDTO>
            {
                IsSuccess = false,
                Message = "Campus not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the campus.");
            return BadRequest(new ResponseDTO<CampusDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the campus.",
                Result = null
            });
        }
    }

    [HttpDelete]
    public async Task<ActionResult> Delete([FromQuery] long campusId, [FromQuery] long userId)
    {
        try
        {
            await _campusService.DeleteCampusService(campusId, userId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Campus deleted successfully"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error while deleting campus with ID {campusId}");
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }

    [HttpGet("Search")]
    public async Task<IActionResult> SearchCampuses(string? keyword, bool? isDeleted)
    {
        try
        {
            _logger.LogInformation("Searching campuses with keyword: {Keyword}, isDeleted: {IsDeleted}", keyword,
                isDeleted);

            var campuses = await _campusService.SearchCampusesService(keyword, isDeleted);

            var campusDTOs = campuses.Select(campus => new CampusDTO
            {
                CampusId = campus.CampusId,
                CampusName = campus.CampusName,
                Address = campus.Address,
                CreatedAt = campus.CreatedAt,
                UpdatedAt = campus.UpdatedAt,
                UpdatedBy = campus.UpdatedBy,
                DeletedBy = campus.DeletedBy,
                IsDeleted = campus.IsDeleted
            }).ToList();

            return Ok(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = true,
                Result = campusDTOs,
                Message = "Successfully searched campuses."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to search campuses.");
            return BadRequest(new ResponseDTO<List<CampusDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while searching for campuses."
            });
        }
    }
}