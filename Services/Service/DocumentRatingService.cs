using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class DocumentRatingService : IDocumentRatingService
{
    private readonly IDocumentRatingRepository _repository;

    public DocumentRatingService(IDocumentRatingRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<DocumentRating>> GetAllRatingsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task<IEnumerable<DocumentRating>> GetRatingsByDocumentIdAsync(Guid documentId)
    {
        return await _repository.GetByDocumentIdAsync(documentId);
    }

    public async Task<DocumentRating?> GetUserRatingAsync(long userId, Guid documentId)
    {
        return await _repository.GetByUserAndDocumentAsync(userId, documentId);
    }

    public async Task AddOrUpdateRatingAsync(DocumentRating rating)
    {
        var existing = await _repository.GetByUserAndDocumentAsync(rating.UserId, rating.DocumentId);
        if (existing != null)
        {
            existing.Rating = rating.Rating;
            existing.RatedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(existing);
        }
        else
        {
            rating.RatedAt = DateTime.UtcNow;
            await _repository.AddAsync(rating);
        }
    }

    public async Task<double> GetAverageRatingAsync(Guid documentId)
    {
        var ratings = await _repository.GetByDocumentIdAsync(documentId);
        if (!ratings.Any()) return 0;

        return ratings.Average(r => r.Rating) ?? 0;
    }

    public async Task<DocumentRating?> GetRatingByIdAsync(int ratingId)
    {
        return await _repository.GetByIdAsync(ratingId);
    }

    public async Task DeleteRatingAsync(int ratingId)
    {
        await _repository.DeleteAsync(ratingId);
    }
}