using Library.Repository.Interface;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SearchController : ControllerBase
{
    private readonly ISearchRepository _searchRepository;

    public SearchController(ISearchRepository searchRepository)
    {
        _searchRepository = searchRepository;
    }

    [HttpGet("all")]
    public async Task<IActionResult> SearchAll([FromQuery] string searchTerm, [FromQuery] int currentUserId)
    {
        var result = await _searchRepository.SearchAllAsync(searchTerm, currentUserId);
        return Ok(result);
    }

    [HttpGet("users")]
    public async Task<IActionResult> SearchUsers([FromQuery] string searchTerm, [FromQuery] int currentUserId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var users = await _searchRepository.SearchUsersAsync(searchTerm, currentUserId, page, pageSize);
        return Ok(users);
    }

    [HttpGet("groups")]
    public async Task<IActionResult> SearchGroups([FromQuery] string searchTerm, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var groups = await _searchRepository.SearchGroupsAsync(searchTerm, page, pageSize);
        return Ok(groups);
    }

    [HttpGet("posts")]
    public async Task<IActionResult> SearchPosts([FromQuery] string searchTerm, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var posts = await _searchRepository.SearchPostsAsync(searchTerm, page, pageSize);
        return Ok(posts);
    }
}