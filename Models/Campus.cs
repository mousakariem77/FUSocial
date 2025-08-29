using System;
using System.Collections.Generic;

namespace Models;

public partial class Campus
{
    public long CampusId { get; set; }

    public string CampusName { get; set; } = null!;

    public string? Address { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Admin? CreatedByNavigation { get; set; }

    public virtual ICollection<PartnerFindingPost> PartnerFindingPosts { get; set; } = new List<PartnerFindingPost>();
}
