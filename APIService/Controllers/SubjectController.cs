using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SubjectController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<SubjectController> _logger;
    private readonly IMajorService _majorService;
    private readonly ISemesterService _semesterService;
    private readonly ISubjectService _subjectService;
    private readonly TokenService _tokenService;


    public SubjectController(ISubjectService subjectService,
        ILogger<SubjectController> logger,
        IAdminService adminService,
        IMajorService majorService,
        ISemesterService semesterService,
        TokenService tokenService
    )
    {
        _subjectService = subjectService;
        _majorService = majorService;
        _adminService = adminService;
        _semesterService = semesterService;
        _logger = logger;
        _tokenService = tokenService;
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
    public async Task<IActionResult> GetAllSubjects()
    {
        try
        {
            _logger.LogInformation("Fetching all majors...");
            var subjects = await _subjectService.GetAllSubjectsService();

            var subjectDTOs = subjects.Select(subject => new SubjectDTO
            {
                SubjectId = subject.SubjectId,
                SubjectName = subject.SubjectName,
                MajorId = subject.MajorId,
                MajorName = subject.Major != null ? subject.Major.MajorName : null,
                SemesterId = subject.SemesterId,
                SemesterName = subject.Semester != null ? subject.Semester.SemesterName : null,
                Description = subject.Description,
                CreatedBy = subject.CreatedBy,
                CreatedAt = subject.CreatedAt,
                UpdatedAt = subject.UpdatedAt,
                UpdatedBy = subject.UpdatedBy,
                DeletedBy = subject.DeletedBy,
                IsDeleted = subject.IsDeleted
            }).ToList();

            _logger.LogInformation("Successfully retrieved all subjects.");
            return Ok(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = true,
                Result = subjectDTOs,
                Message = "Successfully retrieved subject list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve subject list.");
            return BadRequest(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the subject list."
            });
        }
    }

    //Dùng để phân trang
    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllSubjectsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching subjects with pagination...");

            // Đảm bảo limit không quá lớn để tránh lỗi hoặc tải quá tải
            if (limit > 100) limit = 100; // Giới hạn tối đa là 100 items mỗi trang

            // Tính toán OFFSET từ page và limit
            var offset = (page - 1) * limit;

            // Gọi service để lấy danh sách subjects với phân trang
            var subjects = await _subjectService.GetSubjectsWithPaginationService(offset, limit);
            var subjectDTOs = new List<SubjectDTO>();
            foreach (var subject in subjects)
            {
                var subjectDTO = new SubjectDTO
                {
                    SubjectId = subject.SubjectId,
                    SubjectName = subject.SubjectName,
                    MajorId = subject.MajorId,
                    MajorName = subject.Major != null ? subject.Major.MajorName : null,
                    SemesterId = subject.SemesterId,
                    SemesterName = subject.Semester != null ? subject.Semester.SemesterName : null,
                    Description = subject.Description,
                    CreatedBy = subject.CreatedBy,
                    CreatedAt = subject.CreatedAt,
                    UpdatedAt = subject.UpdatedAt,
                    UpdatedBy = subject.UpdatedBy,
                    DeletedBy = subject.DeletedBy,
                    IsDeleted = subject.IsDeleted,

                    // Đổi từ Admin object sang string (FullName)
                    CreatedByName = subject.CreatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(subject.CreatedBy.Value))?.FullName
                        : null,

                    UpdatedByName = subject.UpdatedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(subject.UpdatedBy.Value))?.FullName
                        : null,

                    DeletedByName = subject.DeletedBy.HasValue
                        ? (await _adminService.GetStaffByIdService(subject.DeletedBy.Value))?.FullName
                        : null
                };

                subjectDTOs.Add(subjectDTO);
            }

            // Lấy tổng số Subjects để tính toán số trang
            var totalItems = await _subjectService.GetTotalSubjectsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved subjects with pagination.");

            return Ok(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = true,
                Result = subjectDTOs,
                Message = "Successfully retrieved subject list.",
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
            _logger.LogError(ex, "Failed to retrieve subject list with pagination.");
            return BadRequest(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the subject list."
            });
        }
    }


    [HttpGet("{subjectId}")]
    public async Task<IActionResult> GetSubjectById(long subjectId)
    {
        try
        {
            if (subjectId <= 0)
            {
                _logger.LogWarning("Invalid subject ID: {SubjectId}", subjectId);
                return BadRequest(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid subject ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Fetching subject with ID: {SubjectId}", subjectId);
            var subject = await _subjectService.GetSubjectByIdService(subjectId);

            _logger.LogInformation("Successfully retrieved subject with ID: {SubjectId}", subjectId);
            return Ok(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = true,
                Result = new SubjectDTO
                {
                    SubjectId = subject.SubjectId,
                    SubjectName = subject.SubjectName,
                    MajorId = subject.MajorId,
                    MajorName = subject.Major != null ? subject.Major.MajorName : null,
                    SemesterId = subject.SemesterId,
                    SemesterName = subject.Semester != null ? subject.Semester.SemesterName : null,
                    Description = subject.Description,
                    CreatedBy = subject.CreatedBy,
                    CreatedAt = subject.CreatedAt,
                    UpdatedAt = subject.UpdatedAt,
                    UpdatedBy = subject.UpdatedBy,
                    DeletedBy = subject.DeletedBy,
                    IsDeleted = subject.IsDeleted
                },
                Message = "Successfully retrieved subject information."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Subject not found with ID: {SubjectId}", subjectId);
            return BadRequest(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = false,
                Message = "Subject not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving subject information.");
            return BadRequest(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving subject information.",
                Result = null
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubject(SubjectDTO subjectDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to create subject.");
                return Unauthorized(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            if (subjectDto == null)
            {
                _logger.LogWarning("Received null subject data.");
                return BadRequest(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid subject data.",
                    Result = null
                });
            }

            // Kiểm tra nếu subject đã tồn tại
            var existingSubject = await _subjectService.GetSubjectByNameService(subjectDto.SubjectName);
            if (existingSubject != null)
            {
                _logger.LogWarning("Subject {Name} already exists.", subjectDto.SubjectName);
                return BadRequest(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Subject already exists.", // Đây là thông báo trả về khi subject đã tồn tại
                    Result = null
                });
            }

            _logger.LogInformation("Creating new subject: {Name} by userId: {UserId}", subjectDto.SubjectName, userId);

            var subject = new Subject
            {
                SubjectId = subjectDto.SubjectId,
                MajorId = subjectDto.MajorId,
                SemesterId = subjectDto.SemesterId,
                SubjectName = subjectDto.SubjectName,
                Description = subjectDto.Description,
                CreatedBy = subjectDto.CreatedBy,
                CreatedAt = DateTime.Now
            };

            await _subjectService.CreateSubjectService(subject);

            _logger.LogInformation("Subject created successfully with ID: {SubjectId}", subject.SubjectId);
            return Ok(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = true,
                Message = "Subject created successfully.",
                Result = subjectDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the subject.");
            return BadRequest(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while creating the subject.",
                Result = null
            });
        }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateSubject(SubjectDTO subjectDto)
    {
        try
        {
            var userId = GetTokenFromHeader();

            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to update subject.");
                return Unauthorized(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Updating subject with ID: {SubjectId}", subjectDto.SubjectId);

            var existingSubject = await _subjectService.GetSubjectByIdService(subjectDto.SubjectId);
            if (existingSubject == null)
            {
                _logger.LogWarning("Subject not found with ID: {SubjectId}", subjectDto.SubjectId);
                return NotFound(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Subject not found with the provided ID.",
                    Result = null
                });
            }

            // Kiểm tra xem tên mới có trùng với subject khác không
            var conflictSubject = await _subjectService.GetSubjectByNameService(subjectDto.SubjectName);
            if (conflictSubject != null && conflictSubject.SubjectId != subjectDto.SubjectId)
            {
                _logger.LogWarning("Another subject with the name '{Name}' already exists.", subjectDto.SubjectName);
                return Conflict(new ResponseDTO<SubjectDTO>
                {
                    IsSuccess = false,
                    Message = "Another subject with the same name already exists.",
                    Result = null
                });
            }

            // Thực hiện cập nhật
            existingSubject.SubjectName = subjectDto.SubjectName;
            existingSubject.MajorId = subjectDto.MajorId;
            existingSubject.SemesterId = subjectDto.SemesterId;
            existingSubject.Description = subjectDto.Description;
            existingSubject.UpdatedBy = userId.Value;
            existingSubject.DeletedBy = subjectDto.DeletedBy;
            existingSubject.IsDeleted = subjectDto.IsDeleted;
            existingSubject.UpdatedAt = DateTime.Now;

            await _subjectService.UpdateSubjectService(existingSubject);

            _logger.LogInformation("Subject updated successfully with ID: {SubjectId}", subjectDto.SubjectId);
            return Ok(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = true,
                Message = "Subject updated successfully.",
                Result = subjectDto
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Subject not found with ID: {SubjectId}", subjectDto.SubjectId);
            return BadRequest(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = false,
                Message = "Subject not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the subject.");
            return BadRequest(new ResponseDTO<SubjectDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the subject.",
                Result = null
            });
        }
    }

    [HttpDelete]
    public async Task<ActionResult> Delete([FromQuery] long subjectId, [FromQuery] long userId)
    {
        try
        {
            await _subjectService.DeleteSubjectService(subjectId, userId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Subject deleted successfully"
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
            _logger.LogError(ex, $"Error while deleting subject with ID {subjectId}");
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }

    [HttpGet("SearchSubjects")]
    public async Task<IActionResult> SearchSubjects([FromQuery] string? keyword, [FromQuery] bool? isDeleted)
    {
        try
        {
            _logger.LogInformation("Searching subjects with keyword: {Keyword} and isDeleted: {IsDeleted}", keyword,
                isDeleted);

            var subjects = await _subjectService.SearchSubjectsService(keyword, isDeleted);

            var subjectDTOs = subjects.Select(subject => new SubjectDTO
            {
                SubjectId = subject.SubjectId,
                SubjectName = subject.SubjectName,
                MajorId = subject.MajorId,
                MajorName = subject.Major?.MajorName,
                SemesterId = subject.SemesterId,
                SemesterName = subject.Semester?.SemesterName,
                Description = subject.Description,
                CreatedAt = subject.CreatedAt,
                UpdatedAt = subject.UpdatedAt,
                UpdatedBy = subject.UpdatedBy,
                DeletedBy = subject.DeletedBy,
                IsDeleted = subject.IsDeleted
            }).ToList();

            return Ok(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = true,
                Result = subjectDTOs,
                Message = "Search subjects successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching subjects.");
            return BadRequest(new ResponseDTO<List<SubjectDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "Error occurred while searching subjects."
            });
        }
    }
}