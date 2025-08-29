namespace ClientService.DTO;

public class CommentViewIndexDTO
{
    public List<CommentBasicInfo> ListComments { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
}