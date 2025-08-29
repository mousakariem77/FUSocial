using System;
using System.Collections.Generic;

namespace Models;

public partial class DocumentRating
{
    public int RatingId { get; set; }

    public Guid DocumentId { get; set; }

    public long UserId { get; set; }

    public int? Rating { get; set; }

    public DateTime? RatedAt { get; set; }

    public virtual Document Document { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
