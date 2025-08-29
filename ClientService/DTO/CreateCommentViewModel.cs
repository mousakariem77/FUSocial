using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO;

public class CreateCommentViewModel
{
    [Required(ErrorMessage = "Bài viết không được để trống")]
    public long PostId { get; set; }

    [Required(ErrorMessage = "Nội dung bình luận không được để trống")]
    public string Content { get; set; }

    public long? ParentCommentId { get; set; }

    public List<MentionedUserDTO>? MentionedUsers { get; set; }
}