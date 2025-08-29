using System;
using System.Collections.Generic;

namespace Models;

public partial class Post
{
    public long PostId { get; set; }

    public long UserId { get; set; }

    public long? GroupId { get; set; }

    public Guid? DocumentId { get; set; }

    public long? EventId { get; set; }

    public string? Content { get; set; }

    public string? CustomContent { get; set; }

    public string? MediaUrl { get; set; }

    public string? AccessModifier { get; set; }

    public int? LikeCount { get; set; }

    public string? Status { get; set; }

    public long? SharedPostId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual Document? Document { get; set; }

    public virtual Event? Event { get; set; }

    public virtual Group? Group { get; set; }

    public virtual ICollection<Post> InverseSharedPost { get; set; } = new List<Post>();

    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();

    public virtual ICollection<PostImage> PostImages { get; set; } = new List<PostImage>();

    public virtual Post? SharedPost { get; set; }

    public virtual User User { get; set; } = null!;
}
