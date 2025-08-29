using System;
using System.Collections.Generic;

namespace Models;

public partial class Major
{
    public long MajorId { get; set; }

    public string MajorName { get; set; } = null!;

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Admin? CreatedByNavigation { get; set; }

    public virtual ICollection<PartnerFindingPost> PartnerFindingPosts { get; set; } = new List<PartnerFindingPost>();

    public virtual ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}
