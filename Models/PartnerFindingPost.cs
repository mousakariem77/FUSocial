using System;
using System.Collections.Generic;

namespace Models;

public partial class PartnerFindingPost
{
    public long PartnerFindingPostId { get; set; }

    public long? CampusId { get; set; }

    public long? MajorId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Requirements { get; set; }

    public long CreatedBy { get; set; }

    public string? Status { get; set; }

    public DateTime? CreateAt { get; set; }

    public DateTime? UpdateAt { get; set; }

    public bool? IsDelete { get; set; }

    public virtual Campus? Campus { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual Major? Major { get; set; }

    public virtual ICollection<PartnerFindingPostMember> PartnerFindingPostMembers { get; set; } = new List<PartnerFindingPostMember>();
}
