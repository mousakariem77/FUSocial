using System;
using System.Collections.Generic;

namespace Models;

public partial class PostImage
{
    public Guid ImageId { get; set; }

    public long PostId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public bool? IsPrimary { get; set; }

    public int? ArrangeOrder { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Post Post { get; set; } = null!;
}
