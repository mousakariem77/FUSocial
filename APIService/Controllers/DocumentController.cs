using System.Security.Claims;
using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DocumentController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IDocumentRatingService _documentRatingService;
    private readonly IDocumentService _documentService;
    private readonly FileService _fileService;
    private readonly ILogger<DocumentController> _logger;
    private readonly ISubjectService _subjectService;
    private readonly TokenService _tokenService;
    private readonly IUserService _userService;


    public DocumentController(
        IDocumentService documentService,
        IDocumentRatingService documentRatingService,
        IAdminService adminService,
        ISubjectService subjectService,
        IUserService userService,
        FileService fileService,
        ILogger<DocumentController> logger,
        TokenService tokenService)
    {
        _documentService = documentService;
        _documentRatingService = documentRatingService;
        _adminService = adminService;
        _tokenService = tokenService;
        _subjectService = subjectService;
        _userService = userService;
        _fileService = fileService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllDocuments()
    {
        try
        {
            _logger.LogInformation("Getting list of all documents");
            var documents = await _documentService.GetAllDocumentsService();

            _logger.LogInformation("Successfully retrieved document list: {Count} documents", documents?.Count ?? 0);
            var documentDTOs = documents.Select(document => new DocumentDTO
            {
                DocumentId = document.DocumentId,
                UserId = document.UserId,
                SubjectId = document.SubjectId,
                Title = document.Title,
                Description = document.Description,
                FileType = document.FileType,
                FilePath = document.FilePath,
                Visibility = document.Visibility,
                DownloadCount = document.DownloadCount,
                Status = document.Status,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                DeletedBy = document.DeletedBy
            }).ToList();
            return Ok(new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = true,
                Result = documentDTOs,
                Message = "Successfully retrieved group list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting document list");
            return BadRequest(new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the group list."
            });
        }
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllDocumentsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching documents with pagination...");

            if (limit > 100) limit = 100;
            var offset = (page - 1) * limit;

            var documents = await _documentService.GetDocumentsWithPaginationService(offset, limit);

            var documentDTOs = documents.Select(document => new DocumentDTO
            {
                DocumentId = document.DocumentId,
                UserId = document.UserId,
                SubjectId = document.SubjectId,
                Title = document.Title,
                Description = document.Description,
                FileType = document.FileType,
                FilePath = document.FilePath,
                Visibility = document.Visibility,
                DownloadCount = document.DownloadCount,
                Status = document.Status,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                DeletedBy = document.DeletedBy,
                IsDeleted = document.IsDeleted,
                UpdatedBy = document.UpdatedBy,
                CreatedBy = document.CreatedBy,
                UserFullName = document.User?.FullName ?? "User",
                UserProfilePicture = document.User?.ProfilePicture ?? "/img/avatar.jpg",
                UserEmail = document.User?.Email ?? "Email"
            }).ToList();

            var totalItems = await _documentService.GetTotalDocumentsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved documents with pagination.");

            return Ok(new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = true,
                Result = documentDTOs,
                Message = "Successfully retrieved document list.",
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
            _logger.LogError(ex, "Failed to retrieve document list with pagination.");
            return BadRequest(new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the document list."
            });
        }
    }


    [HttpGet("content/{documentId}")]
    public async Task<IActionResult> GetDocumentContent(Guid documentId)
    {
        try
        {
            _logger.LogInformation("Getting document content: {DocumentId}", documentId);

            var document = await _documentService.GetDocumentByIdService(documentId);
            if (document == null) return NotFound(new { success = false, message = "Document not found" });

            // Get file content from Azure Blob Storage
            var content = await _fileService.GetFileContentAsync(document.FilePath);
            if (string.IsNullOrEmpty(content))
                return BadRequest(new { success = false, message = "Cannot read document content" });

            return Ok(new
            {
                success = true,
                content,
                title = document.Title,
                author = "Author", // Replace with actual information
                //createdDate = document.CreatedAt.ToString("dd/MM/yyyy"),
                fileType = document.FileType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting document content: {DocumentId}", documentId);
            return BadRequest(new { success = false, message = "An error occurred while loading content" });
        }
    }


    [HttpGet("{documentId}")]
    public async Task<IActionResult> GetDocumentById(Guid documentId)
    {
        try
        {
            if (documentId == Guid.Empty)
                return BadRequest(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid Document ID.",
                    Result = null
                });

            _logger.LogInformation("Getting document information: {DocumentId}", documentId);

            var document = await _documentService.GetDocumentByIdService(documentId);

            if (document == null)
                return NotFound(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Message = "Document not found with the provided ID.",
                    Result = null
                });

            var averageRating = await _documentRatingService.GetAverageRatingAsync(document.DocumentId);

            var dto = new DocumentDTO
            {
                DocumentId = document.DocumentId,
                UserId = document.UserId,
                SubjectId = document.SubjectId,
                Title = document.Title,
                Description = document.Description,
                FileType = document.FileType,
                FilePath = document.FilePath,
                Visibility = document.Visibility,
                DownloadCount = document.DownloadCount,
                Status = document.Status,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                UpdatedBy = document.UpdatedBy,
                UpdatedByName = document.UpdatedByNavigation?.FullName ?? "No one",
                IsDeleted = document.IsDeleted,
                DeletedBy = document.DeletedBy,
                DeletedByName = document.IsDeleted == true ? document.User?.FullName ?? "Unknown" : "No one",
                UserFullName = document.User?.FullName ?? "User",
                UserProfilePicture = document.User?.ProfilePicture ?? "/img/avatar.jpg",
                UserEmail = document.User?.Email ?? "Email",
                AverageRating = averageRating,
                SubjectName = document.Subject?.SubjectName ?? "No subject",
                SemesterName = document.Subject?.Semester?.SemesterName ?? "No semester",
                MajorName = document.Subject?.Major?.MajorName ?? "No major"
            };
            ;
            ;

            return Ok(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = true,
                Message = "Successfully retrieved document information.",
                Result = dto
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, $"Document not found with ID: {documentId}");
            return NotFound(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = "Document not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting document information: {DocumentId}", documentId);
            return StatusCode(500, new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving Document information.",
                Result = null
            });
        }
    }


    [HttpPost]
    public async Task<IActionResult> CreateDocument([FromForm] DocumentDTO documentDto, IFormFile file)
    {
        try
        {
            _logger.LogInformation("Creating new document: {Title}", documentDto.Title);

            // Check validation
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid data when creating document");
                return Unauthorized(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid data.",
                    Result = null
                });
            }

            // Check if subject exists
            var subject = await _subjectService.GetSubjectByIdService(documentDto.SubjectId.Value);
            if (subject == null)
            {
                _logger.LogWarning("Subject does not exist: {SubjectId}", documentDto.SubjectId);
                return BadRequest(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Message = "Subject does not exist.",
                    Result = null
                });
            }


            if (!documentDto.CreatedBy.HasValue)
                if (!documentDto.UserId.HasValue)
                {
                    _logger.LogWarning("Missing document creator information");
                    return BadRequest(new ResponseDTO<DocumentDTO>
                    {
                        IsSuccess = false,
                        Message = "No creator specified.",
                        Result = null
                    });
                }

            User user = null; // Changed from var user = null;
            if (documentDto.UserId.HasValue) user = await _userService.GetUserByIdService(documentDto.UserId.Value);


            // Handle file upload - similar to PostController
            string filePath = null;
            string fileType = null;
            if (file != null && file.Length > 0)
            {
                _logger.LogInformation("Processing file upload: {FileName}, {Size} bytes",
                    file.FileName, file.Length);

                filePath = await _fileService.UploadFileAsync(file);
                fileType = file.ContentType;

                if (fileType != null && fileType.Length > 50) // Assuming column has length 50
                {
                    fileType = fileType.Substring(0, 47) + "...";
                    // Or simplify
                    fileType = Path.GetExtension(file.FileName).ToUpper() + " File";
                }
            }
            else
            {
                _logger.LogWarning("No file uploaded");
                return BadRequest(new
                {
                    success = false,
                    data = (object)null,
                    message = "Please upload a document file"
                });
            }

            // Create Document object
            var document = new Document
            {
                Title = documentDto.Title,
                Description = documentDto.Description,
                SubjectId = documentDto.SubjectId,
                UserId = documentDto.UserId,
                //GroupId = documentDto.GroupId,
                CreatedBy = documentDto.CreatedBy,
                FilePath = filePath,
                FileType = fileType,
                Visibility = documentDto.Visibility,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            await _documentService.CreateDocumentService(document);

            _logger.LogInformation("Document created successfully: {Id}", document.DocumentId);

            var createdDocumentDto = new DocumentDTO
            {
                DocumentId = document.DocumentId,
                Title = document.Title,
                Description = document.Description,
                SubjectId = document.SubjectId,
                UserId = document.UserId,
                CreatedBy = document.CreatedBy,
                FilePath = document.FilePath,
                FileType = document.FileType,
                Visibility = document.Visibility,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt
            };
            return Ok(new ResponseDTO<DocumentDTO>

            {
                IsSuccess = true,
                Message = "Document created successfully.",
                Result = createdDocumentDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating new document: {Message}", ex.Message);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = $"Error while creating document: {ex.Message}",
                Result = null
            });
        }
    }

    // Add endpoint to get subject list - to avoid conflict with DocumentController 
    [HttpGet("subject/{subjectId}")]
    public async Task<IActionResult> GetDocumentsBySubject(long subjectId)
    {
        try
        {
            _logger.LogInformation("Getting document list by subject: {SubjectId}", subjectId);
            var documents = await _documentService.GetDocumentsBySubjectService(subjectId);

            _logger.LogInformation("Successfully retrieved document list by subject: {Count} documents",
                documents?.Count ?? 0);

            return Ok(new
            {
                success = true,
                data = documents,
                message = "Successfully retrieved document list by subject"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting document list by subject: {SubjectId}", subjectId);
            return StatusCode(500, new
            {
                success = false,
                data = new List<object>(),
                message = $"Error while getting document list by subject: {ex.Message}"
            });
        }
    }


    [HttpPut("{documentId}")]
    public async Task<IActionResult> UpdateDocument(Guid documentId, [FromForm] DocumentDTO documentDto,
        IFormFile file = null)
    {
        try
        {
            _logger.LogInformation("===== UPDATING DOCUMENT =====");
            _logger.LogInformation("DocumentId: {DocumentId}", documentId);
            _logger.LogInformation("DocumentDto data: {@DocumentDTO}", documentDto.ToString());

            if (file != null)
                _logger.LogInformation(
                    "File uploaded: Name = {FileName}, Size = {Size}, ContentType = {ContentType}",
                    file.FileName, file.Length, file.ContentType);
            else
                _logger.LogInformation("No file uploaded.");

            // ✅ Get user information from token (JWT)
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                _logger.LogError("Cannot get UserId from token.");
                return Unauthorized("User not logged in.");
            }

            var userId = int.Parse(userIdClaim.Value); // Person updating

            // Check if document exists
            var existingDocument = await _documentService.GetDocumentByIdService(documentId);
            if (existingDocument == null)
            {
                _logger.LogWarning("Document not found: {DocumentId}", documentId);
                return NotFound(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Result = documentDto,
                    Message = "Document not found for update."
                });
            }

            // Check validation
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("ModelState is invalid: {Errors}",
                    ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return BadRequest(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Result = documentDto,
                    Message = "Invalid data."
                });
            }

            // Check if subject exists
            if (existingDocument.SubjectId != documentDto.SubjectId)
            {
                var subject = await _subjectService.GetSubjectByIdService(documentDto.SubjectId.Value);
                if (subject == null)
                {
                    _logger.LogWarning("Subject does not exist: {SubjectId}", documentDto.SubjectId);
                    return BadRequest(new
                    {
                        success = false,
                        data = (object)null,
                        message = "Subject does not exist"
                    });
                }
            }

            // Handle file
            var filePath = existingDocument.FilePath;
            var fileType = existingDocument.FileType;
            if (file != null && file.Length > 0)
            {
                _logger.LogInformation("Processing new file upload: {FileName}, {Size} bytes", file.FileName,
                    file.Length);
                filePath = await _fileService.UploadImageAsync(file);
                fileType = file.ContentType;
            }

            // Update
            existingDocument.Title = documentDto.Title;
            existingDocument.Description = documentDto.Description;
            existingDocument.SubjectId = documentDto.SubjectId;
            existingDocument.FilePath = filePath;
            existingDocument.FileType = fileType;
            existingDocument.Visibility = documentDto.Visibility;
            existingDocument.UpdatedAt = DateTime.Now;
            existingDocument.UpdatedBy = documentDto.UpdatedBy;
            existingDocument.IsDeleted = documentDto.IsDeleted;
            existingDocument.DeletedBy = documentDto.DeletedBy;

            await _documentService.UpdateDocumentService(existingDocument);

            _logger.LogInformation("✅ Document updated successfully: {DocumentId}", documentId);
            return Ok(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = true,
                Result = documentDto,
                Message = "Document updated successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Document not found with ID: {DocumentId}", documentId);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = "Document not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error while updating document: {DocumentId}", documentId);
            _logger.LogError("Internal error details: {Inner}", ex.InnerException?.Message);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = $"Error while updating document: {ex.Message}",
                Result = null
            });
        }
    }


    [HttpDelete("{documentId}")]
    public async Task<IActionResult> DeleteDocument(Guid documentId, long userId)
    {
        try
        {
            await _documentService.DeleteDocumentService(documentId, userId);
            _logger.LogInformation("Document deleted successfully: {DocumentId}", documentId);

            return Ok(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = true,
                Message = "Document deleted successfully.",
                Result = null
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, $"Document not found with ID: {documentId}");

            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = "Document not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting document: {DocumentId}", documentId);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = $"Error while deleting document: {ex.Message}",
                Result = null
            });
        }
    }


    [HttpGet("search")]
    public async Task<IActionResult> SearchDocuments(
        [FromQuery] string? keyword,
        [FromQuery] string? visibility,
        [FromQuery] string? status,
        [FromQuery] long? subjectId, // ✅ Add subjectId parameter
        [FromQuery] bool? isDeleted = false
    )
    {
        try
        {
            _logger.LogInformation("Searching for documents with keyword: {Keyword}, SubjectId: {SubjectId}", keyword,
                subjectId);
            var documents = await _documentService.SearchDocumentsService(
                keyword, visibility, status, subjectId, isDeleted
            );
            var documentDTOs = documents.Select(document => new DocumentDTO
            {
                DocumentId = document.DocumentId,
                UserId = document.UserId,
                SubjectId = document.SubjectId,
                Title = document.Title,
                Description = document.Description,
                FileType = document.FileType,
                FilePath = document.FilePath,
                Visibility = document.Visibility,
                DownloadCount = document.DownloadCount,
                Status = document.Status,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                DeletedBy = document.DeletedBy,
                UserFullName = document.User?.FullName ?? "User",
                UserEmail = document.User?.Email ?? "Email",
                UserProfilePicture = document.User?.ProfilePicture ?? "/img/avatar.jpg",

            }).ToList();
            return Ok(new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = true,
                Message = "Search completed successfully.",
                Result = documentDTOs
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while searching for documents with keyword: {Keyword}, SubjectId: {SubjectId}",
                keyword,
                subjectId);
            return StatusCode(500, new ResponseDTO<List<DocumentDTO>>
            {
                IsSuccess = false,
                Message = "An error occurred while searching for documents.",
                Result = null
            });
        }
    }


    [HttpPut("increment-download/{documentId}")]
    public async Task<IActionResult> IncrementDownloadCount(Guid documentId)
    {
        try
        {
            _logger.LogInformation("Incrementing download count for document: {DocumentId}", documentId);

            // Check if document exists
            var existingDocument = await _documentService.GetDocumentByIdService(documentId);
            if (existingDocument == null)
            {
                _logger.LogWarning("Document not found to increment download count: {DocumentId}", documentId);
                return NotFound(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Result = null,
                    Message = "Document not found."
                });
            }

            // Increment download count
            existingDocument.DownloadCount = (existingDocument.DownloadCount ?? 0) + 1;
            existingDocument.UpdatedAt = DateTime.Now;

            await _documentService.UpdateDocumentService(existingDocument);

            _logger.LogInformation(
                "Successfully incremented download count for document: {DocumentId}, Current download count: {DownloadCount}",
                documentId, existingDocument.DownloadCount);

            return Ok(new ResponseDTO<int>
            {
                IsSuccess = true,
                Result = existingDocument.DownloadCount ?? 0,
                Message = "Download count incremented successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, $"Document not found with ID: {documentId}");

            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = "Document not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while incrementing download count for document: {DocumentId}", documentId);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = $"Error while incrementing download count: {ex.Message}",
                Result = null
            });
        }
    }

    [HttpGet("download/{documentId}")]
    public async Task<IActionResult> DownloadDocument(Guid documentId)
    {
        try
        {
            _logger.LogInformation("Processing document download request: {DocumentId}", documentId);

            // Get document information
            var document = await _documentService.GetDocumentByIdService(documentId);
            if (document == null)
            {
                _logger.LogWarning("Document not found for download: {DocumentId}", documentId);
                return NotFound(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Result = null,
                    Message = "Document not found."
                });
            }

            if (string.IsNullOrEmpty(document.FilePath))
            {
                _logger.LogWarning("File does not exist or path is invalid: {FilePath}", document.FilePath);
                return NotFound(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Result = null,
                    Message = "File does not exist."
                });
            }

            // Increment download count
            //document.DownloadCount = (document.DownloadCount ?? 0) + 1;
            document.UpdatedAt = DateTime.Now;
            await _documentService.UpdateDocumentService(document);

            // Download file from URL
            using var httpClient = new HttpClient();
            var response = await httpClient.GetAsync(document.FilePath);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Cannot download file from URL: {Url}", document.FilePath);
                return BadRequest(new ResponseDTO<DocumentDTO>
                {
                    IsSuccess = false,
                    Message = "Cannot download file from saved path.",
                    Result = null
                });
            }

            var fileBytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = Path.GetFileName(document.FilePath) ?? $"{document.Title}.bin";

            _logger.LogInformation("Document downloaded successfully: {FileName}", fileName);

            return File(fileBytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while downloading document: {DocumentId}, {Message}", documentId, ex.Message);
            return BadRequest(new ResponseDTO<DocumentDTO>
            {
                IsSuccess = false,
                Message = $"Error while downloading document: {ex.Message}",
                Result = null
            });
        }
    }
}