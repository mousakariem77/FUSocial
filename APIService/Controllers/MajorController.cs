using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

[Route("api/[controller]")]
[ApiController]
public class MajorController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<MajorController> _logger;
    private readonly IMajorService _majorService;
    private readonly TokenService _tokenService;

    public MajorController(IAdminService adminService, IMajorService majorRepository, TokenService tokenService,
        ILogger<MajorController> logger)
    {
        _majorService = majorRepository;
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
    public async Task<IActionResult> GetAllMajors()
    {
        try
        {
            _logger.LogInformation("Fetching all majors...");
            var majors = await _majorService.GetAllMajorsService();

            var majorDTOs = majors.Select(major => new MajorDTO
            {
                MajorId = major.MajorId,
                MajorName = major.MajorName,
                Description = major.Description,
                CreatedBy = major.CreatedBy,
                CreatedAt = major.CreatedAt,
                UpdatedAt = major.UpdatedAt,
                UpdatedBy = major.UpdatedBy,
                DeletedBy = major.DeletedBy,
                IsDeleted = major.IsDeleted
            }).ToList();

            _logger.LogInformation("Successfully retrieved all majors.");
            return Ok(new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = true,
                Result = majorDTOs,
                Message = "Successfully retrieved major list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve major list.");
            return BadRequest(new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the major list."
            });
        }
    }

    //Dùng để phân trang
    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllMajorsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching majors with pagination...");

            // Đảm bảo limit không quá lớn để tránh lỗi hoặc tải quá tải
            if (limit > 100) limit = 100; // Giới hạn tối đa là 100 items mỗi trang

            // Tính toán OFFSET từ page và limit
            var offset = (page - 1) * limit;

            // Gọi service để lấy danh sách majors với phân trang
            var majors = await _majorService.GetMajorsWithPaginationService(offset, limit);
            var majorDTOs = new List<MajorDTO>();
            foreach (var major in majors)
            {
                var majorDTO = new MajorDTO
                {
                    MajorId = major.MajorId,
                    MajorName = major.MajorName,
                    Description = major.Description,
                    CreatedBy = major.CreatedBy,
                    CreatedAt = major.CreatedAt,
                    UpdatedAt = major.UpdatedAt,
                    UpdatedBy = major.UpdatedBy,
                    DeletedBy = major.DeletedBy,
                    IsDeleted = major.IsDeleted,

                    // Đổi từ Admin object sang string (FullName)
                    CreatedByName = major.CreatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(major.CreatedBy.Value))?.FullName
                        : null,

                    UpdatedByName = major.UpdatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(major.UpdatedBy.Value))?.FullName
                        : null,

                    DeletedByName = major.DeletedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(major.DeletedBy.Value))?.FullName
                        : null
                };

                majorDTOs.Add(majorDTO);
            }


            // Lấy tổng số Majors để tính toán số trang
            var totalItems = await _majorService.GetTotalMajorsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved majors with pagination.");

            return Ok(new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = true,
                Result = majorDTOs,
                Message = "Successfully retrieved major list.",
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
            _logger.LogError(ex, "Failed to retrieve major list with pagination.");
            return BadRequest(new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the major list."
            });
        }
    }


    [HttpGet("{majorId}")]
    public async Task<IActionResult> GetMajorById(long majorId)
    {
        try
        {
            if (majorId <= 0)
            {
                _logger.LogWarning("Invalid major ID: {MajorId}", majorId);
                return BadRequest(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid major ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Fetching major with ID: {MajorId}", majorId);
            var major = await _majorService.GetMajorByIdService(majorId);

            _logger.LogInformation("Successfully retrieved major with ID: {MajorId}", majorId);
            return Ok(new ResponseDTO<MajorDTO>
            {
                IsSuccess = true,
                Result = new MajorDTO
                {
                    MajorId = major.MajorId,
                    MajorName = major.MajorName,
                    Description = major.Description,
                    CreatedBy = major.CreatedBy,
                    CreatedAt = major.CreatedAt,
                    UpdatedAt = major.UpdatedAt,
                    UpdatedBy = major.UpdatedBy,
                    DeletedBy = major.DeletedBy,
                    IsDeleted = major.IsDeleted
                },
                Message = "Successfully retrieved major information."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Major not found with ID: {MajorId}", majorId);
            return BadRequest(new ResponseDTO<MajorDTO>
            {
                IsSuccess = false,
                Message = "Major not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving major information.");
            return BadRequest(new ResponseDTO<MajorDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving major information.",
                Result = null
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateMajor(MajorDTO majorDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to create major.");
                return Unauthorized(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            if (majorDto == null)
            {
                _logger.LogWarning("Received null major data.");
                return BadRequest(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid major data.",
                    Result = null
                });
            }

            // Kiểm tra nếu Major đã tồn tại
            var existingMajor = await _majorService.GetMajorByNameService(majorDto.MajorName);
            if (existingMajor != null)
            {
                _logger.LogWarning("Major {Name} already exists.", majorDto.MajorName);
                return BadRequest(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Major already exists.", // Đây là thông báo trả về khi Major đã tồn tại
                    Result = null
                });
            }

            _logger.LogInformation("Creating new major: {Name} by userId: {UserId}", majorDto.MajorName, userId);

            var major = new Major
            {
                MajorId = majorDto.MajorId,
                MajorName = majorDto.MajorName,
                Description = majorDto.Description,
                CreatedBy = majorDto.CreatedBy,
                CreatedAt = DateTime.Now
            };

            await _majorService.CreateMajorService(major);

            _logger.LogInformation("Major created successfully with ID: {MajorId}", major.MajorId);
            return Ok(new ResponseDTO<MajorDTO>
            {
                IsSuccess = true,
                Message = "Major created successfully.",
                Result = majorDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the major.");
            return BadRequest(new ResponseDTO<MajorDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while creating the major.",
                Result = null
            });
        }
    }


    [HttpPut]
    public async Task<IActionResult> UpdateMajor(MajorDTO majorDto)
    {
        try
        {
            var userId = GetTokenFromHeader();
            Console.WriteLine("==============: " + userId);

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to update major.");
                return Unauthorized(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Updating major with ID: {MajorId}", majorDto.MajorId);

            var existingMajor = await _majorService.GetMajorByIdService(majorDto.MajorId);
            if (existingMajor == null)
            {
                _logger.LogWarning("Major not found with ID: {MajorId}", majorDto.MajorId);
                return NotFound(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Major not found with the provided ID.",
                    Result = null
                });
            }

            // Kiểm tra xem tên mới có trùng với major khác không
            var conflictMajor = await _majorService.GetMajorByNameService(majorDto.MajorName);
            if (conflictMajor != null && conflictMajor.MajorId != majorDto.MajorId)
            {
                _logger.LogWarning("Another major with the name '{Name}' already exists.", majorDto.MajorName);
                return Conflict(new ResponseDTO<MajorDTO>
                {
                    IsSuccess = false,
                    Message = "Another major with the same name already exists.",
                    Result = null
                });
            }

            // Thực hiện cập nhật
            existingMajor.MajorName = majorDto.MajorName;
            existingMajor.Description = majorDto.Description;
            existingMajor.UpdatedBy = userId.Value;
            existingMajor.DeletedBy = majorDto.DeletedBy;
            existingMajor.IsDeleted = majorDto.IsDeleted;
            existingMajor.UpdatedAt = DateTime.Now;

            await _majorService.UpdateMajorService(existingMajor);

            _logger.LogInformation("Major updated successfully with ID: {MajorId}", majorDto.MajorId);
            return Ok(new ResponseDTO<MajorDTO>
            {
                IsSuccess = true,
                Message = "Major updated successfully.",
                Result = majorDto
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Major not found with ID: {MajorId}", majorDto.MajorId);
            return BadRequest(new ResponseDTO<MajorDTO>
            {
                IsSuccess = false,
                Message = "Major not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the major.");
            return BadRequest(new ResponseDTO<MajorDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the major.",
                Result = null
            });
        }
    }

    [HttpDelete]
    public async Task<ActionResult> Delete([FromQuery] long majorId, [FromQuery] long userId)
    {
        try
        {
            await _majorService.DeleteMajorService(majorId, userId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Major deleted successfully"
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
            _logger.LogError(ex, $"Error while deleting major with ID {majorId}");
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchMajors(
        [FromQuery] string? keyword,
        [FromQuery] bool? isDeleted = false
    )
    {
        try
        {
            _logger.LogInformation("Đang tìm kiếm ngành học với từ khóa: {Keyword}", keyword);

            var majors = await _majorService.SearchAndFilterMajorsService(keyword, isDeleted);

            var majorDTOs = majors.Select(major => new MajorDTO
            {
                MajorId = major.MajorId,
                MajorName = major.MajorName,
                Description = major.Description,
                CreatedAt = major.CreatedAt,
                UpdatedAt = major.UpdatedAt,
                UpdatedBy = major.UpdatedBy,
                DeletedBy = major.DeletedBy,
                IsDeleted = major.IsDeleted
            }).ToList();

            return Ok(new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = true,
                Message = "Tìm kiếm ngành học thành công.",
                Result = majorDTOs
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm ngành học với từ khóa: {Keyword}", keyword);
            return StatusCode(500, new ResponseDTO<List<MajorDTO>>
            {
                IsSuccess = false,
                Message = "Đã xảy ra lỗi khi tìm kiếm ngành học.",
                Result = null
            });
        }
    }
}