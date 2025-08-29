using Models;

namespace Services.IService;

public interface IPostImageService
{
    Task<List<PostImage>> GetAllPostImagesService();
    Task<List<PostImage>> GetPostImagesByPostIdService(long postId);
    Task<List<PostImage>> AddPostImagesService(List<PostImage> postImages);
    Task<PostImage> GetPrimaryImageService(long postId);
}