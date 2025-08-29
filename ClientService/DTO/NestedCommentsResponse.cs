namespace ClientService.DTO;

public class NestedCommentsResponse
{
    public List<CommentWithRepliesDTO> Comments { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}