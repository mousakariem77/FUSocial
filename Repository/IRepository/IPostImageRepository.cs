using Models;

namespace Repository.IRepository;

public interface IPostImageRepository
{
    Task<List<PostImage>> GetAllPostImagesAsync();
    Task<List<PostImage>> GetPostImagesByPostIdAsync(long postId);
    Task<List<PostImage>> AddPostImagesAsync(List<PostImage> postImages);
    Task<PostImage> GetPrimaryImageAsync(long postId);
}