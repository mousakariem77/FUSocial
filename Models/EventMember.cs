using System;
using System.Collections.Generic;

namespace Models;

public partial class EventMember
{
    public long EventMemberId { get; set; }

    public long? UserId { get; set; }

    public long? AdminId { get; set; }

    public long EventId { get; set; }

    public string? Role { get; set; }

    public string? Status { get; set; }

    public string MemberType { get; set; } = null!;

    public DateTime? CreateAt { get; set; }

    public DateTime? UpdateAt { get; set; }

    public bool IsDelete { get; set; }

    public virtual Admin? Admin { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual User? User { get; set; }
}
