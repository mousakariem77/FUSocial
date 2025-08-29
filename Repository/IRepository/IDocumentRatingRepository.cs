using Models;

namespace Repository.IRepository;

public interface IDocumentRatingRepository
{
    Task<IEnumerable<DocumentRating>> GetAllAsync();
    Task<DocumentRating?> GetByIdAsync(int ratingId);
    Task<IEnumerable<DocumentRating>> GetByDocumentIdAsync(Guid documentId);
    Task<DocumentRating?> GetByUserAndDocumentAsync(long userId, Guid documentId);
    Task AddAsync(DocumentRating rating);
    Task UpdateAsync(DocumentRating rating);
    Task DeleteAsync(int ratingId);
}