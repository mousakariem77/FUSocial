using APIService.DTO;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DocumentRatingController : ControllerBase
{
    private readonly IDocumentRatingService _documentRatingService;
    private readonly IDocumentService _documentService;
    private readonly ILogger<DocumentRatingController> _logger;
    private readonly IUserService _userService;

    public DocumentRatingController(
        IDocumentRatingService documentRatingService,
        IDocumentService documentService,
        IUserService userService,
        ILogger<DocumentRatingController> logger)
    {
        _documentRatingService = documentRatingService;
        _documentService = documentService;
        _userService = userService;
        _logger = logger;
    }


    [HttpGet]
    public async Task<IActionResult> GetAllRatings()
    {
        try
        {
            _logger.LogInformation("Getting all document ratings");

            var ratings = await _documentRatingService.GetAllRatingsAsync();

            if (ratings == null || !ratings.Any())
                return Ok(new ResponseDTO<IEnumerable<DocumentRatingDTO>>
                {
                    IsSuccess = true,
                    Message = "No ratings found.",
                    Result = new List<DocumentRatingDTO>()
                });

            var ratingDTOs = ratings.Select(r => new DocumentRatingDTO
            {
                RatingId = r.RatingId,
                DocumentId = r.DocumentId,
                UserId = r.UserId,
                Rating = r.Rating ?? 0,
                RatedAt = r.RatedAt ?? DateTime.UtcNow
            }).ToList();

            _logger.LogInformation("Successfully retrieved all ratings: {Count} ratings", ratings.Count());

            return Ok(new ResponseDTO<IEnumerable<DocumentRatingDTO>>
            {
                IsSuccess = true,
                Result = ratingDTOs,
                Message = "Successfully retrieved all ratings."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting all document ratings");
            return BadRequest(new ResponseDTO<IEnumerable<DocumentRatingDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while getting all document ratings."
            });
        }
    }

    [HttpGet("document/{documentId}")]
    public async Task<IActionResult> GetRatingsByDocument(Guid documentId)
    {
        try
        {
            _logger.LogInformation("Getting ratings list for document: {DocumentId}", documentId);

            // Check if document exists
            var document = await _documentService.GetDocumentByIdService(documentId);
            if (document == null)
                return NotFound(new ResponseDTO<IEnumerable<DocumentRatingDTO>>
                {
                    IsSuccess = false,
                    Message = "Document not found with the provided ID.",
                    Result = null
                });

            var ratings = await _documentRatingService.GetRatingsByDocumentIdAsync(documentId);
            var averageRating = await _documentRatingService.GetAverageRatingAsync(documentId);

            var ratingDTOs = ratings.Select(r => new DocumentRatingDTO
            {
                RatingId = r.RatingId,
                DocumentId = r.DocumentId,
                UserId = r.UserId,
                Rating = r.Rating ?? 0,
                RatedAt = r.RatedAt ?? DateTime.UtcNow
            }).ToList();

            _logger.LogInformation(
                "Successfully retrieved ratings list: {Count} ratings, average rating: {AverageRating}",
                ratings?.Count() ?? 0, averageRating);

            return Ok(new ResponseDTO<DocumentAverageRatingDTO>
            {
                IsSuccess = true,
                Result = new DocumentAverageRatingDTO
                {
                    Ratings = ratingDTOs,
                    AverageRating = averageRating,
                    TotalRatings = ratings?.Count() ?? 0
                },
                Message = "Successfully retrieved ratings list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting ratings list for document: {DocumentId}", documentId);
            return BadRequest(new ResponseDTO<IEnumerable<DocumentRatingDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while getting ratings list."
            });
        }
    }

    [HttpGet("user/{userId}/document/{documentId}")]
    public async Task<IActionResult> GetUserRating(long userId, Guid documentId)
    {
        try
        {
            _logger.LogInformation("Getting rating from user {UserId} for document {DocumentId}", userId,
                documentId);

            // Check if document exists
            var document = await _documentService.GetDocumentByIdService(documentId);
            if (document == null)
                return NotFound(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "Document not found with the provided ID.",
                    Result = null
                });

            // Check if user exists
            var user = await _userService.GetUserByIdService(userId);
            if (user == null)
                return NotFound(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "User not found with the provided ID.",
                    Result = null
                });

            var rating = await _documentRatingService.GetUserRatingAsync(userId, documentId);

            if (rating == null)
                return Ok(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = true,
                    Message = "User has not rated this document yet.",
                    Result = null
                });

            var ratingDTO = new DocumentRatingDTO
            {
                RatingId = rating.RatingId,
                DocumentId = rating.DocumentId,
                UserId = rating.UserId,
                Rating = rating.Rating ?? 0,
                RatedAt = rating.RatedAt ?? DateTime.UtcNow
            };

            _logger.LogInformation(
                "Successfully retrieved user rating: User {UserId}, Document {DocumentId}, Rating {Rating}",
                userId, documentId, rating.Rating);

            return Ok(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = true,
                Result = ratingDTO,
                Message = "Successfully retrieved user rating."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting rating from user {UserId} for document {DocumentId}", userId,
                documentId);
            return BadRequest(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while getting user rating."
            });
        }
    }

    [HttpGet("average/{documentId}")]
    public async Task<IActionResult> GetAverageRating(Guid documentId)
    {
        try
        {
            _logger.LogInformation("Getting average rating for document: {DocumentId}", documentId);

            // Check if document exists
            var document = await _documentService.GetDocumentByIdService(documentId);
            if (document == null)
                return NotFound(new ResponseDTO<DocumentRating>
                {
                    IsSuccess = false,
                    Message = "Document not found with the provided ID.",
                    Result = null
                });

            var averageRating = await _documentRatingService.GetAverageRatingAsync(documentId);
            var ratings = await _documentRatingService.GetRatingsByDocumentIdAsync(documentId);
            var totalRatings = ratings.Count();

            _logger.LogInformation(
                "Successfully retrieved average rating: Document {DocumentId}, Average rating {AverageRating}, Total ratings {TotalRatings}",
                documentId, averageRating, totalRatings);

            return Ok(new ResponseDTO<DocumentAverageRatingDTO>
            {
                IsSuccess = true,
                Result = new DocumentAverageRatingDTO
                {
                    AverageRating = averageRating,
                    TotalRatings = totalRatings
                },
                Message = "Successfully retrieved average rating."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting average rating for document: {DocumentId}", documentId);
            return BadRequest(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while getting average rating."
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> AddRating([FromBody] DocumentRatingDTO ratingDto)
    {
        try
        {
            _logger.LogInformation(
                "Adding new rating: User {UserId}, Document {DocumentId}, Rating {Rating}",
                ratingDto.UserId, ratingDto.DocumentId, ratingDto.Rating);

            if (!ModelState.IsValid)
                return BadRequest(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid data.",
                    Result = null
                });

            var document = await _documentService.GetDocumentByIdService(ratingDto.DocumentId);
            if (document == null)
                return NotFound(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "Document does not exist.",
                    Result = null
                });

            var user = await _userService.GetUserByIdService(ratingDto.UserId);
            if (user == null)
                return NotFound(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "User does not exist.",
                    Result = null
                });

            if (ratingDto.Rating < 1 || ratingDto.Rating > 5)
                return BadRequest(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "Rating value must be from 1 to 5.",
                    Result = null
                });

            var rating = new DocumentRating
            {
                DocumentId = ratingDto.DocumentId,
                UserId = ratingDto.UserId,
                Rating = ratingDto.Rating,
                RatedAt = DateTime.UtcNow
            };

            await _documentRatingService.AddOrUpdateRatingAsync(rating);

            var updatedRating = await _documentRatingService.GetUserRatingAsync(ratingDto.UserId, ratingDto.DocumentId);
            var averageRating = await _documentRatingService.GetAverageRatingAsync(ratingDto.DocumentId);

            var resultDto = new DocumentRatingDTO
            {
                RatingId = updatedRating.RatingId,
                DocumentId = updatedRating.DocumentId,
                UserId = updatedRating.UserId,
                Rating = updatedRating.Rating ?? 0,
                RatedAt = updatedRating.RatedAt ?? DateTime.UtcNow
            };

            return Ok(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = true,
                Message = "Document rated successfully.",
                Result = resultDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when adding rating: {Message}", ex.Message);
            return StatusCode(500, new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = false,
                Message = $"System error: {ex.Message}",
                Result = null
            });
        }
    }


    [HttpDelete("{ratingId}")]
    public async Task<IActionResult> DeleteRating(int ratingId)
    {
        try
        {
            _logger.LogInformation("Deleting rating: {RatingId}", ratingId);

            // Get and check if rating exists
            var rating = await _documentRatingService.GetRatingByIdAsync(ratingId);
            if (rating == null)
            {
                _logger.LogWarning("Rating not found for deletion: {RatingId}", ratingId);
                return NotFound(new ResponseDTO<DocumentRatingDTO>
                {
                    IsSuccess = false,
                    Message = "Rating not found for deletion.",
                    Result = null
                });
            }

            await _documentRatingService.DeleteRatingAsync(ratingId);
            _logger.LogInformation("Successfully deleted rating: {RatingId}", ratingId);

            return Ok(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = true,
                Result = null,
                Message = "Rating deleted successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when deleting rating: {RatingId}", ratingId);
            return BadRequest(new ResponseDTO<DocumentRatingDTO>
            {
                IsSuccess = false,
                Message = $"Error when deleting rating: {ex.Message}",
                Result = null
            });
        }
    }
}