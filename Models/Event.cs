using System;
using System.Collections.Generic;

namespace Models;

public partial class Event
{
    public long EventId { get; set; }

    public long? UserId { get; set; }

    public string Name { get; set; } = null!;

    public string? Type { get; set; }

    public string? Description { get; set; }

    public string? Location { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? MediaUrl { get; set; }

    public DateTime? CreateAt { get; set; }

    public long? CreateBy { get; set; }

    public long? CreateByAdminId { get; set; }

    public DateTime? UpdateAt { get; set; }

    public long? UpdateBy { get; set; }

    public long? UpdateByAdminId { get; set; }

    public DateTime? DeleteAt { get; set; }

    public long? DeleteByAdminId { get; set; }

    public string? Status { get; set; }

    public bool IsDelete { get; set; }

    public bool IsActive { get; set; }

    public virtual Admin? CreateByAdmin { get; set; }

    public virtual User? CreateByNavigation { get; set; }

    public virtual Admin? DeleteByAdmin { get; set; }

    public virtual ICollection<EventMember> EventMembers { get; set; } = new List<EventMember>();

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual ICollection<Post> Posts { get; set; } = new List<Post>();

    public virtual Admin? UpdateByAdmin { get; set; }

    public virtual User? UpdateByNavigation { get; set; }

    public virtual User? User { get; set; }
}
