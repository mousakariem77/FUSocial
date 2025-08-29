using System;
using System.Collections.Generic;

namespace Models;

public partial class PartnerFindingPostMember
{
    public long PartnerFindingPostMemberId { get; set; }

    public long PartnerFindingPostId { get; set; }

    public long UserId { get; set; }

    public string? Role { get; set; }

    public string? Status { get; set; }

    public DateTime? CreateAt { get; set; }

    public DateTime? UpdateAt { get; set; }

    public virtual PartnerFindingPost PartnerFindingPost { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
