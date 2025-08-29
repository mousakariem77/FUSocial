using Models;

namespace Services.IService;

public interface IDocumentRatingService
{
    Task<IEnumerable<DocumentRating>> GetRatingsByDocumentIdAsync(Guid documentId);
    Task<DocumentRating?> GetUserRatingAsync(long userId, Guid documentId);
    Task AddOrUpdateRatingAsync(DocumentRating rating);
    Task<double> GetAverageRatingAsync(Guid documentId);

    Task<DocumentRating?> GetRatingByIdAsync(int ratingId);
    Task DeleteRatingAsync(int ratingId);

    Task<IEnumerable<DocumentRating>> GetAllRatingsAsync();
}