using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

[Route("api/[controller]")]
[ApiController]
public class SemesterController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<SemesterController> _logger;
    private readonly ISemesterService _semesterService;
    private readonly TokenService _tokenService;


    public SemesterController(IAdminService adminService, ISemesterService semesterRepository,
        TokenService tokenService,
        ILogger<SemesterController> logger)
    {
        _semesterService = semesterRepository;
        _tokenService = tokenService;
        _adminService = adminService;
        _logger = logger;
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
    public async Task<IActionResult> GetAllSemesters()
    {
        try
        {
            _logger.LogInformation("Fetching all semesters...");
            var semesters = await _semesterService.GetAllSemestersService();

            var semesterDTOs = semesters.Select(semester => new SemesterDTO
            {
                SemesterId = semester.SemesterId,
                SemesterName = semester.SemesterName,
                Description = semester.Description,
                CreatedBy = semester.CreatedBy,
                CreatedAt = semester.CreatedAt,
                UpdatedAt = semester.UpdatedAt,
                UpdatedBy = semester.UpdatedBy,
                DeletedBy = semester.DeletedBy,
                IsDeleted = semester.IsDeleted
            }).ToList();

            _logger.LogInformation("Successfully retrieved all semesters.");
            return Ok(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = true,
                Result = semesterDTOs,
                Message = "Successfully retrieved semester list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve semester list.");
            return BadRequest(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the semester list."
            });
        }
    }

    //Dùng để phân trang
    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllSemestersPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching semesters with pagination...");

            // Đảm bảo limit không quá lớn để tránh lỗi hoặc tải quá tải
            if (limit > 100) limit = 100; // Giới hạn tối đa là 100 items mỗi trang

            // Tính toán OFFSET từ page và limit
            var offset = (page - 1) * limit;

            // Gọi service để lấy danh sách semesters với phân trang
            var semesters = await _semesterService.GetSemestersWithPaginationService(offset, limit);
            var semesterDTOs = new List<SemesterDTO>();
            foreach (var semester in semesters)
            {
                var semesterDTO = new SemesterDTO
                {
                    SemesterId = semester.SemesterId,
                    SemesterName = semester.SemesterName,
                    Description = semester.Description,
                    CreatedBy = semester.CreatedBy,
                    CreatedAt = semester.CreatedAt,
                    UpdatedAt = semester.UpdatedAt,
                    UpdatedBy = semester.UpdatedBy,
                    DeletedBy = semester.DeletedBy,
                    IsDeleted = semester.IsDeleted,

                    // Đổi từ Admin object sang string (FullName)
                    CreatedByName = semester.CreatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(semester.CreatedBy.Value))?.FullName
                        : null,

                    UpdatedByName = semester.UpdatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(semester.UpdatedBy.Value))?.FullName
                        : null,

                    DeletedByName = semester.DeletedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(semester.DeletedBy.Value))?.FullName
                        : null
                };

                semesterDTOs.Add(semesterDTO);
            }

            // Lấy tổng số semesters để tính toán số trang
            var totalItems = await _semesterService.GetTotalSemestersCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved semesters with pagination.");

            return Ok(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = true,
                Result = semesterDTOs,
                Message = "Successfully retrieved semester list.",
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
            _logger.LogError(ex, "Failed to retrieve semester list with pagination.");
            return BadRequest(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the semester list."
            });
        }
    }


    [HttpGet("{semesterId}")]
    public async Task<IActionResult> GetSemesterById(long semesterId)
    {
        try
        {
            if (semesterId <= 0)
            {
                _logger.LogWarning("Invalid semester ID: {SemesterId}", semesterId);
                return BadRequest(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid semester ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Fetching semester with ID: {SemesterId}", semesterId);
            var semester = await _semesterService.GetSemesterByIdService(semesterId);

            _logger.LogInformation("Successfully retrieved semester with ID: {SemesterId}", semesterId);
            return Ok(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = true,
                Result = new SemesterDTO
                {
                    SemesterId = semester.SemesterId,
                    SemesterName = semester.SemesterName,
                    Description = semester.Description,
                    CreatedBy = semester.CreatedBy,
                    CreatedAt = semester.CreatedAt,
                    UpdatedAt = semester.UpdatedAt,
                    UpdatedBy = semester.UpdatedBy,
                    DeletedBy = semester.DeletedBy,
                    IsDeleted = semester.IsDeleted
                },
                Message = "Successfully retrieved semester information."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Semester not found with ID: {SemesterId}", semesterId);
            return BadRequest(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = false,
                Message = "Semester not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving semester information.");
            return BadRequest(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving semester information.",
                Result = null
            });
        }
    }


    [HttpPost]
    public async Task<IActionResult> CreateSemester(SemesterDTO semesterDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to create semester.");
                return Unauthorized(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            if (semesterDto == null)
            {
                _logger.LogWarning("Received null semester data.");
                return BadRequest(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid semester data.",
                    Result = null
                });
            }

            // Kiểm tra nếu Semester đã tồn tại
            var existingSemester = await _semesterService.GetSemesterByNameService(semesterDto.SemesterName);
            if (existingSemester != null)
            {
                _logger.LogWarning("Semester {Name} already exists.", semesterDto.SemesterName);
                return BadRequest(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Semester already exists.",
                    Result = null
                });
            }

            _logger.LogInformation("Creating new semester: {Name} by userId: {UserId}", semesterDto.SemesterName,
                userId);

            var semester = new Semester
            {
                SemesterId = semesterDto.SemesterId,
                SemesterName = semesterDto.SemesterName,
                Description = semesterDto.Description,
                CreatedBy = semesterDto.CreatedBy,
                CreatedAt = DateTime.Now
            };

            await _semesterService.CreateSemesterService(semester);

            _logger.LogInformation("Semester created successfully with ID: {SemesterId}", semester.SemesterId);
            return Ok(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = true,
                Message = "Semester created successfully.",
                Result = semesterDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the semester.");
            return BadRequest(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while creating the semester.",
                Result = null
            });
        }
    }


    [HttpPut]
    public async Task<IActionResult> UpdateSemester(SemesterDTO semesterDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to update semester.");
                return Unauthorized(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Updating semester with ID: {SemesterId}", semesterDto.SemesterId);

            var existingSemester = await _semesterService.GetSemesterByIdService(semesterDto.SemesterId);
            if (existingSemester == null)
            {
                _logger.LogWarning("Semester not found with ID: {SemesterId}", semesterDto.SemesterId);
                return NotFound(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Semester not found with the provided ID.",
                    Result = null
                });
            }

            // Kiểm tra xem tên mới có trùng với semester khác không
            var conflictSemester = await _semesterService.GetSemesterByNameService(semesterDto.SemesterName);
            if (conflictSemester != null && conflictSemester.SemesterId != semesterDto.SemesterId)
            {
                _logger.LogWarning("Another semester with the name '{Name}' already exists.", semesterDto.SemesterName);
                return Conflict(new ResponseDTO<SemesterDTO>
                {
                    IsSuccess = false,
                    Message = "Another semester with the same name already exists.",
                    Result = null
                });
            }

            // Thực hiện cập nhật
            existingSemester.SemesterName = semesterDto.SemesterName;
            existingSemester.Description = semesterDto.Description;
            existingSemester.UpdatedBy = userId.Value;
            existingSemester.DeletedBy = semesterDto.DeletedBy;
            existingSemester.IsDeleted = semesterDto.IsDeleted;
            existingSemester.UpdatedAt = DateTime.Now;

            await _semesterService.UpdateSemesterService(existingSemester);

            _logger.LogInformation("Semester updated successfully with ID: {SemesterId}", semesterDto.SemesterId);
            return Ok(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = true,
                Message = "Semester updated successfully.",
                Result = semesterDto
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Semester not found with ID: {SemesterId}", semesterDto.SemesterId);
            return BadRequest(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = false,
                Message = "Semester not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the semester.");
            return BadRequest(new ResponseDTO<SemesterDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the semester.",
                Result = null
            });
        }
    }

    [HttpDelete]
    public async Task<ActionResult> Delete([FromQuery] long semesterId, [FromQuery] long userId)
    {
        try
        {
            await _semesterService.DeleteSemesterService(semesterId, userId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Semester deleted successfully"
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
            _logger.LogError(ex, $"Error while deleting semester with ID {semesterId}");
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }

    [HttpGet("SearchSemesters")]
    public async Task<IActionResult> SearchSemesters(string? keyword, bool? isDeleted)
    {
        try
        {
            _logger.LogInformation("Searching semesters with keyword: {Keyword}, isDeleted: {IsDeleted}", keyword,
                isDeleted);

            var semesters = await _semesterService.SearchSemestersAsync(keyword, isDeleted);

            var semesterDTOs = semesters.Select(semester => new SemesterDTO
            {
                SemesterId = semester.SemesterId,
                SemesterName = semester.SemesterName,
                Description = semester.Description,
                CreatedAt = semester.CreatedAt,
                UpdatedAt = semester.UpdatedAt,
                UpdatedBy = semester.UpdatedBy,
                DeletedBy = semester.DeletedBy,
                IsDeleted = semester.IsDeleted
            }).ToList();

            _logger.LogInformation("Search completed successfully.");

            return Ok(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = true,
                Result = semesterDTOs,
                Message = "Search completed successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching semesters.");
            return BadRequest(new ResponseDTO<List<SemesterDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while searching semesters."
            });
        }
    }
}