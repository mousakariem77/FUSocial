using System;
using System.Collections.Generic;

namespace Models;

public partial class Group
{
    public long GroupId { get; set; }

    public string Name { get; set; } = null!;

    public long CreatedBy { get; set; }

    public string? Description { get; set; }

    public bool? IsActive { get; set; }

    public string? PrivacyLevel { get; set; }

    public string? MediaUrl { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();

    public virtual ICollection<Post> Posts { get; set; } = new List<Post>();

    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
}
