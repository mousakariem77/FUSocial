using System;
using System.Collections.Generic;

namespace Models;

public partial class Admin
{
    public long AdminId { get; set; }

    public string FullName { get; set; } = null!;

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? Location { get; set; }

    public string? ProfilePicture { get; set; }

    public string Role { get; set; } = null!;

    public string? Permissions { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LoginAt { get; set; }

    public DateTime? LogoutAt { get; set; }

    public virtual ICollection<Campus> Campuses { get; set; } = new List<Campus>();

    public virtual ICollection<Document> DocumentCreatedByNavigations { get; set; } = new List<Document>();

    public virtual ICollection<Document> DocumentUpdatedByNavigations { get; set; } = new List<Document>();

    public virtual ICollection<Event> EventCreateByAdmins { get; set; } = new List<Event>();

    public virtual ICollection<Event> EventDeleteByAdmins { get; set; } = new List<Event>();

    public virtual ICollection<EventMember> EventMembers { get; set; } = new List<EventMember>();

    public virtual ICollection<Event> EventUpdateByAdmins { get; set; } = new List<Event>();

    public virtual ICollection<Feedback> FeedbackCreateByAdmins { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackDeleteByAdmins { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackUpdateByAdmins { get; set; } = new List<Feedback>();

    public virtual ICollection<Major> Majors { get; set; } = new List<Major>();

    public virtual ICollection<Semester> Semesters { get; set; } = new List<Semester>();

    public virtual ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}
