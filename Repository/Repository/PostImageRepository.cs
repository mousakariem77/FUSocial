using Microsoft.EntityFrameworkCore;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class PostImageRepository : IPostImageRepository
{
    private readonly FusContext _context;

    public PostImageRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<List<PostImage>> GetAllPostImagesAsync()
    {
        return await _context.PostImages.ToListAsync();
    }

    public async Task<List<PostImage>> GetPostImagesByPostIdAsync(long postId)
    {
        return await _context.PostImages
            .Where(pi => pi.PostId == postId && !(pi.IsDeleted ?? false))
            .OrderBy(pi => pi.ArrangeOrder)
            .ToListAsync();
    }

    public async Task<List<PostImage>> AddPostImagesAsync(List<PostImage> postImages)
    {
        if (postImages == null || !postImages.Any())
            throw new ArgumentException("Post images cannot be null or empty.", nameof(postImages));

        await _context.PostImages.AddRangeAsync(postImages);
        await _context.SaveChangesAsync();
        return postImages;
    }

    public async Task<PostImage> GetPrimaryImageAsync(long postId)
    {
        return await _context.PostImages
            .Where(pi => pi.PostId == postId && !(pi.IsDeleted ?? false) && (pi.IsPrimary ?? false))
            .FirstOrDefaultAsync();
    }
}