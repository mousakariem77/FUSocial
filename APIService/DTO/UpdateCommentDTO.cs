namespace APIService.DTO;

public class UpdateCommentDTO
{
    public string Content { get; set; }
    public List<MentionedUserDTO>? MentionedUsers { get; set; }
}