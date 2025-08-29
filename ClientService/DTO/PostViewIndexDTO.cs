namespace ClientService.DTO;

public class PostViewIndexDTO
{
    public List<PostDTO> ListPosts { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
}