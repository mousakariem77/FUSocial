using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class DocumentRatingRepository : IDocumentRatingRepository
{
    private readonly FusContext _context;
    private readonly ILogger<DocumentRatingRepository> _logger;


    public DocumentRatingRepository(FusContext context, ILogger<DocumentRatingRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<DocumentRating>> GetAllAsync()
    {
        return await _context.DocumentRatings.ToListAsync();
    }

    public async Task<DocumentRating?> GetByIdAsync(int ratingId)
    {
        return await _context.DocumentRatings.FindAsync(ratingId);
    }

    public async Task<IEnumerable<DocumentRating>> GetByDocumentIdAsync(Guid documentId)
    {
        return await _context.DocumentRatings
            .Where(r => r.DocumentId == documentId)
            .Select(r => new DocumentRating
            {
                RatingId = r.RatingId,
                DocumentId = r.DocumentId,
                UserId = r.UserId,
                Rating = r.Rating,
                RatedAt = r.RatedAt
            })
            .ToListAsync();
    }

    public async Task<DocumentRating?> GetByUserAndDocumentAsync(long userId, Guid documentId)
    {
        return await _context.DocumentRatings
            .FirstOrDefaultAsync(r => r.UserId == userId && r.DocumentId == documentId);
    }

    public async Task AddAsync(DocumentRating rating)
    {
        _context.DocumentRatings.Add(rating);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(DocumentRating rating)
    {
        _context.DocumentRatings.Update(rating);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int ratingId)
    {
        var rating = await _context.DocumentRatings.FindAsync(ratingId);
        if (rating != null)
        {
            _context.DocumentRatings.Remove(rating);
            await _context.SaveChangesAsync();
        }
    }
}