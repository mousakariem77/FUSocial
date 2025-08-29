using System;
using System.Collections.Generic;

namespace Models;

public partial class Like
{
    public long LikeId { get; set; }

    public long UserId { get; set; }

    public long? PostId { get; set; }

    public long? CommentId { get; set; }

    public string? Type { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Comment? Comment { get; set; }

    public virtual Post? Post { get; set; }

    public virtual User User { get; set; } = null!;
}
