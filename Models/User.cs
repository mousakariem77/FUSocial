using System;
using System.Collections.Generic;

namespace Models;

public partial class User
{
    public long UserId { get; set; }

    public long? CampusId { get; set; }

    public string FullName { get; set; } = null!;

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? StudentId { get; set; }

    public bool? IsAlumni { get; set; }

    public string? ProfilePicture { get; set; }

    public string? CoverPicture { get; set; }

    public DateTime? LoginAt { get; set; }

    public DateTime? LogoutAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual ICollection<DocumentRating> DocumentRatings { get; set; } = new List<DocumentRating>();

    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();

    public virtual ICollection<Event> EventCreateByNavigations { get; set; } = new List<Event>();

    public virtual ICollection<EventMember> EventMembers { get; set; } = new List<EventMember>();

    public virtual ICollection<Event> EventUpdateByNavigations { get; set; } = new List<Event>();

    public virtual ICollection<Event> EventUsers { get; set; } = new List<Event>();

    public virtual ICollection<Feedback> FeedbackCreateByUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackUpdateByUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Friend> FriendUserId1Navigations { get; set; } = new List<Friend>();

    public virtual ICollection<Friend> FriendUserId2Navigations { get; set; } = new List<Friend>();

    public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();

    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();

    public virtual ICollection<Message> MessageReceivers { get; set; } = new List<Message>();

    public virtual ICollection<Message> MessageSenders { get; set; } = new List<Message>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<PartnerFindingPostMember> PartnerFindingPostMembers { get; set; } = new List<PartnerFindingPostMember>();

    public virtual ICollection<PartnerFindingPost> PartnerFindingPosts { get; set; } = new List<PartnerFindingPost>();

    public virtual ICollection<Post> Posts { get; set; } = new List<Post>();

    public virtual ICollection<Report> ReportHandlers { get; set; } = new List<Report>();

    public virtual ICollection<Report> ReportReporters { get; set; } = new List<Report>();
}
