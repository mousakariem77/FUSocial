using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO;

public class UpdateCommentViewModel
{
    [Required(ErrorMessage = "ID bình luận không được để trống")]
    public long CommentId { get; set; }

    [Required(ErrorMessage = "Nội dung bình luận không được để trống")]
    public string Content { get; set; }
}