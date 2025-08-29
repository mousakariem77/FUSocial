using System;
using System.Collections.Generic;

namespace Models;

public partial class Comment
{
    public long CommentId { get; set; }

    public long PostId { get; set; }

    public long UserId { get; set; }

    public long? ParentCommentId { get; set; }

    public int ThreadId { get; set; }

    public string? Content { get; set; }

    public string? Status { get; set; }

    public int? LikeCount { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ICollection<Comment> InverseParentComment { get; set; } = new List<Comment>();

    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();

    public virtual Comment? ParentComment { get; set; }

    public virtual Post Post { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
