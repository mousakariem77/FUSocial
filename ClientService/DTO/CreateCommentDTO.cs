namespace ClientService.DTO;

public class CreateCommentDTO
{
    public long PostId { get; set; }
    public string Content { get; set; }
    public long? ParentCommentId { get; set; }
    public List<MentionedUserDTO>? MentionedUsers { get; set; }
}