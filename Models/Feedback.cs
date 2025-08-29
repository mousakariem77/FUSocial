using System;
using System.Collections.Generic;

namespace Models;

public partial class Feedback
{
    public long FeedbackId { get; set; }

    public long EventId { get; set; }

    public long? UserId { get; set; }

    public int? FeedbackRate { get; set; }

    public string? FeedbackComment { get; set; }

    public long? CreateByUserId { get; set; }

    public long? CreateByAdminId { get; set; }

    public DateTime? CreateAt { get; set; }

    public long? UpdateByUserId { get; set; }

    public long? UpdateByAdminId { get; set; }

    public DateTime? UpdateAt { get; set; }

    public long? DeleteByAdminId { get; set; }

    public DateTime? DeleteAt { get; set; }

    public bool IsDelete { get; set; }

    public virtual Admin? CreateByAdmin { get; set; }

    public virtual User? CreateByUser { get; set; }

    public virtual Admin? DeleteByAdmin { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual Admin? UpdateByAdmin { get; set; }

    public virtual User? UpdateByUser { get; set; }

    public virtual User? User { get; set; }
}
