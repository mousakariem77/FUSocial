using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class PostImageService : IPostImageService
{
    private readonly IPostImageRepository _postImageRepository;

    public PostImageService(IPostImageRepository postImageRepository)
    {
        _postImageRepository = postImageRepository;
    }

    public async Task<List<PostImage>> GetAllPostImagesService()
    {
        return await _postImageRepository.GetAllPostImagesAsync();
    }

    public async Task<List<PostImage>> GetPostImagesByPostIdService(long postId)
    {
        return await _postImageRepository.GetPostImagesByPostIdAsync(postId);
    }

    public async Task<List<PostImage>> AddPostImagesService(List<PostImage> postImages)
    {
        return await _postImageRepository.AddPostImagesAsync(postImages);
    }

    public async Task<PostImage> GetPrimaryImageService(long postId)
    {
        return await _postImageRepository.GetPrimaryImageAsync(postId);
    }
}