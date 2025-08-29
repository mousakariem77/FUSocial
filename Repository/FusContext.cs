using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository;

public partial class FusContext : DbContext
{
    public FusContext()
    {
    }

    public FusContext(DbContextOptions<FusContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Admin> Admins { get; set; }

    public virtual DbSet<Campus> Campuses { get; set; }

    public virtual DbSet<Comment> Comments { get; set; }

    public virtual DbSet<Document> Documents { get; set; }

    public virtual DbSet<DocumentRating> DocumentRatings { get; set; }

    public virtual DbSet<Event> Events { get; set; }

    public virtual DbSet<EventMember> EventMembers { get; set; }

    public virtual DbSet<Feedback> Feedbacks { get; set; }

    public virtual DbSet<Friend> Friends { get; set; }

    public virtual DbSet<Group> Groups { get; set; }

    public virtual DbSet<GroupMember> GroupMembers { get; set; }

    public virtual DbSet<Like> Likes { get; set; }

    public virtual DbSet<Major> Majors { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<PartnerFindingPost> PartnerFindingPosts { get; set; }

    public virtual DbSet<PartnerFindingPostMember> PartnerFindingPostMembers { get; set; }

    public virtual DbSet<Post> Posts { get; set; }

    public virtual DbSet<PostImage> PostImages { get; set; }

    public virtual DbSet<Report> Reports { get; set; }

    public virtual DbSet<Semester> Semesters { get; set; }

    public virtual DbSet<Subject> Subjects { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
<<<<<<< HEAD
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=LAPTOP-DT9JEAJM\\SQLEXPRESS;Database=FUS;uid=sa;pwd=12345;encrypt=true;trustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
=======
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https: //go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
             => optionsBuilder.UseSqlServer("Server=localhost,1433;Database=FUS;User Id=sa;Password=yourStrong(!)Password;Encrypt=False;TrustServerCertificate=True");   
   protected override void OnModelCreating(ModelBuilder modelBuilder)
>>>>>>> project
    {
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.HasKey(e => e.AdminId).HasName("PK__Admin__719FE4E8B6F38E8E");

            entity.ToTable("Admin");

            entity.HasIndex(e => e.Username, "UQ__Admin__536C85E498D6009E").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__Admin__A9D10534721F1F1D").IsUnique();

            entity.Property(e => e.AdminId).HasColumnName("AdminID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DateOfBirth).HasColumnName("Date_of_birth");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("Full_name");
            entity.Property(e => e.Gender).HasMaxLength(10);
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("Is_Active");
            entity.Property(e => e.Location).HasMaxLength(255);
            entity.Property(e => e.LoginAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Login_at");
            entity.Property(e => e.LogoutAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Logout_at");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("Phone_number");
            entity.Property(e => e.ProfilePicture)
                .HasMaxLength(512)
                .HasColumnName("Profile_picture");
            entity.Property(e => e.Role)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.Username)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Campus>(entity =>
        {
            entity.HasKey(e => e.CampusId).HasName("PK__Campus__FD598D3678195CE0");

            entity.ToTable("Campus");

            entity.HasIndex(e => e.CampusName, "UQ__Campus__3AA2FF2595CCF0EC").IsUnique();

            entity.Property(e => e.CampusId).HasColumnName("CampusID");
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.CampusName)
                .HasMaxLength(255)
                .HasColumnName("Campus_name");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Campuses)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK__Campus__Created___44FF419A");
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(e => e.CommentId).HasName("PK__Comments__C3B4DFAA44B4CAC8");

            entity.Property(e => e.CommentId).HasColumnName("CommentID");
            entity.Property(e => e.Content).HasColumnType("ntext");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.LikeCount)
                .HasDefaultValue(0)
                .HasColumnName("Like_count");
            entity.Property(e => e.ParentCommentId).HasColumnName("ParentCommentID");
            entity.Property(e => e.PostId).HasColumnName("PostID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("active");
            entity.Property(e => e.ThreadId).HasColumnName("ThreadID");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.ParentComment).WithMany(p => p.InverseParentComment)
                .HasForeignKey(d => d.ParentCommentId)
                .HasConstraintName("FK__Comments__Parent__625A9A57");

            entity.HasOne(d => d.Post).WithMany(p => p.Comments)
                .HasForeignKey(d => d.PostId)
                .HasConstraintName("FK__Comments__PostID__607251E5");

            entity.HasOne(d => d.User).WithMany(p => p.Comments)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Comments__UserID__6166761E");
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(e => e.DocumentId).HasName("PK__Document__1ABEEF6F73DD3730");

            entity.Property(e => e.DocumentId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("DocumentID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.DownloadCount)
                .HasDefaultValue(0)
                .HasColumnName("Download_count");
            entity.Property(e => e.FilePath)
                .HasMaxLength(500)
                .HasColumnName("File_path");
            entity.Property(e => e.FileType).HasMaxLength(50);
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("active");
            entity.Property(e => e.SubjectId).HasColumnName("SubjectID");
            entity.Property(e => e.Title).HasMaxLength(255);
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Visibility)
                .HasMaxLength(20)
                .HasDefaultValue("public");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.DocumentCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK__Documents__Creat__19DFD96B");

            entity.HasOne(d => d.Subject).WithMany(p => p.Documents)
                .HasForeignKey(d => d.SubjectId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__Documents__Subje__17F790F9");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.DocumentUpdatedByNavigations)
                .HasForeignKey(d => d.UpdatedBy)
                .HasConstraintName("FK__Documents__Updat__18EBB532");

            entity.HasOne(d => d.User).WithMany(p => p.Documents)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Documents__UserI__17036CC0");
        });

        modelBuilder.Entity<DocumentRating>(entity =>
        {
            entity.HasKey(e => e.RatingId).HasName("PK__Document__FCCDF85C39CAF929");

            entity.Property(e => e.RatingId).HasColumnName("RatingID");
            entity.Property(e => e.DocumentId).HasColumnName("DocumentID");
            entity.Property(e => e.RatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Document).WithMany(p => p.DocumentRatings)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_DocumentRatings_Document");

            entity.HasOne(d => d.User).WithMany(p => p.DocumentRatings)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DocumentRatings_User");
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.EventId).HasName("PK__Event__7944C810BCCA16C0");

            entity.ToTable("Event");

            entity.Property(e => e.CreateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteAt).HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Location).HasMaxLength(255);
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Pending");
            entity.Property(e => e.Type).HasMaxLength(100);
            entity.Property(e => e.UpdateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.CreateByNavigation).WithMany(p => p.EventCreateByNavigations)
                .HasForeignKey(d => d.CreateBy)
                .HasConstraintName("FK_Event_CreateBy");

            entity.HasOne(d => d.CreateByAdmin).WithMany(p => p.EventCreateByAdmins)
                .HasForeignKey(d => d.CreateByAdminId)
                .HasConstraintName("FK_Event_CreateByAdmin");

            entity.HasOne(d => d.DeleteByAdmin).WithMany(p => p.EventDeleteByAdmins)
                .HasForeignKey(d => d.DeleteByAdminId)
                .HasConstraintName("FK_Event_DeleteByAdmin");

            entity.HasOne(d => d.UpdateByNavigation).WithMany(p => p.EventUpdateByNavigations)
                .HasForeignKey(d => d.UpdateBy)
                .HasConstraintName("FK_Event_UpdateBy");

            entity.HasOne(d => d.UpdateByAdmin).WithMany(p => p.EventUpdateByAdmins)
                .HasForeignKey(d => d.UpdateByAdminId)
                .HasConstraintName("FK_Event_UpdateByAdmin");

            entity.HasOne(d => d.User).WithMany(p => p.EventUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Event_UserId");
        });

        modelBuilder.Entity<EventMember>(entity =>
        {
            entity.HasKey(e => e.EventMemberId).HasName("PK__EventMem__0C81031172AADAEF");

            entity.ToTable("EventMember");

            entity.Property(e => e.CreateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.MemberType).HasMaxLength(20);
            entity.Property(e => e.Role).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.UpdateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Admin).WithMany(p => p.EventMembers)
                .HasForeignKey(d => d.AdminId)
                .HasConstraintName("FK_EventMember_Admin");

            entity.HasOne(d => d.Event).WithMany(p => p.EventMembers)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_EventMember_Event");

            entity.HasOne(d => d.User).WithMany(p => p.EventMembers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_EventMember_User");
        });

        modelBuilder.Entity<Feedback>(entity =>
        {
            entity.HasKey(e => e.FeedbackId).HasName("PK__Feedback__6A4BEDF6B2AFAE65");

            entity.ToTable("Feedback");

            entity.Property(e => e.FeedbackId).HasColumnName("FeedbackID");
            entity.Property(e => e.CreateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DeleteAt).HasColumnType("datetime");
            entity.Property(e => e.FeedbackComment)
                .HasMaxLength(1000)
                .HasColumnName("Feedback_Comment");
            entity.Property(e => e.FeedbackRate).HasColumnName("Feedback_Rate");
            entity.Property(e => e.UpdateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.CreateByAdmin).WithMany(p => p.FeedbackCreateByAdmins)
                .HasForeignKey(d => d.CreateByAdminId)
                .HasConstraintName("FK_Feedback_CreateByAdmin");

            entity.HasOne(d => d.CreateByUser).WithMany(p => p.FeedbackCreateByUsers)
                .HasForeignKey(d => d.CreateByUserId)
                .HasConstraintName("FK_Feedback_CreateByUser");

            entity.HasOne(d => d.DeleteByAdmin).WithMany(p => p.FeedbackDeleteByAdmins)
                .HasForeignKey(d => d.DeleteByAdminId)
                .HasConstraintName("FK_Feedback_DeleteByAdmin");

            entity.HasOne(d => d.Event).WithMany(p => p.Feedbacks)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_Feedback_Event");

            entity.HasOne(d => d.UpdateByAdmin).WithMany(p => p.FeedbackUpdateByAdmins)
                .HasForeignKey(d => d.UpdateByAdminId)
                .HasConstraintName("FK_Feedback_UpdateByAdmin");

            entity.HasOne(d => d.UpdateByUser).WithMany(p => p.FeedbackUpdateByUsers)
                .HasForeignKey(d => d.UpdateByUserId)
                .HasConstraintName("FK_Feedback_UpdateByUser");

            entity.HasOne(d => d.User).WithMany(p => p.FeedbackUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Feedback_User");
        });

        modelBuilder.Entity<Friend>(entity =>
        {
            entity.HasKey(e => e.FriendId).HasName("PK__Friends__A2CF65637FDB9AD8");

            entity.HasIndex(e => new { e.UserId1, e.UserId2 }, "UQ__Friends__284763943628EBB4").IsUnique();

            entity.Property(e => e.FriendId).HasColumnName("FriendID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("active");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId1).HasColumnName("UserID1");
            entity.Property(e => e.UserId2).HasColumnName("UserID2");

            entity.HasOne(d => d.UserId1Navigation).WithMany(p => p.FriendUserId1Navigations)
                .HasForeignKey(d => d.UserId1)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Friends__UserID1__01142BA1");

            entity.HasOne(d => d.UserId2Navigation).WithMany(p => p.FriendUserId2Navigations)
                .HasForeignKey(d => d.UserId2)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Friends__UserID2__02084FDA");
        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasKey(e => e.GroupId).HasName("PK__Groups__149AF30A4D341F6D");

            entity.Property(e => e.GroupId).HasColumnName("GroupID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.Description).HasColumnType("ntext");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("Is_active");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.Name).HasMaxLength(255);
            entity.Property(e => e.PrivacyLevel)
                .HasMaxLength(100)
                .HasDefaultValue("public")
                .HasColumnName("Privacy_level");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Groups)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Groups__Created___6D0D32F4");
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.HasKey(e => e.GroupMemberId).HasName("PK__Group_me__344812B215B498B9");

            entity.ToTable("Group_members");

            entity.HasIndex(e => new { e.GroupId, e.UserId }, "UQ_Group_User").IsUnique();

            entity.Property(e => e.GroupMemberId).HasColumnName("GroupMemberID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.GroupId).HasColumnName("GroupID");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("Is_active");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.JoinedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Joined_at");
            entity.Property(e => e.Role)
                .HasMaxLength(50)
                .HasDefaultValue("member");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("approved");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Group).WithMany(p => p.GroupMembers)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK__Group_mem__Group__778AC167");

            entity.HasOne(d => d.User).WithMany(p => p.GroupMembers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Group_mem__UserI__787EE5A0");
        });

        modelBuilder.Entity<Like>(entity =>
        {
            entity.HasKey(e => e.LikeId).HasName("PK__Likes__A2922CF4B1CF20FD");

            entity.Property(e => e.LikeId).HasColumnName("LikeID");
            entity.Property(e => e.CommentId).HasColumnName("CommentID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.PostId).HasColumnName("PostID");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .HasDefaultValue("post");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Comment).WithMany(p => p.Likes)
                .HasForeignKey(d => d.CommentId)
                .HasConstraintName("FK__Likes__CommentID__6AEFE058");

            entity.HasOne(d => d.Post).WithMany(p => p.Likes)
                .HasForeignKey(d => d.PostId)
                .HasConstraintName("FK__Likes__PostID__69FBBC1F");

            entity.HasOne(d => d.User).WithMany(p => p.Likes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Likes__UserID__690797E6");
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.HasKey(e => e.MajorId).HasName("PK__Majors__D5B8BFB18804DC34");

            entity.HasIndex(e => e.MajorName, "UQ__Majors__0FC23E708DF10B03").IsUnique();

            entity.Property(e => e.MajorId).HasColumnName("MajorID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.MajorName)
                .HasMaxLength(255)
                .HasColumnName("Major_name");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Majors)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK__Majors__Created___5629CD9C");
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__Messages__C87C037C38667BE0");

            entity.Property(e => e.MessageId).HasColumnName("MessageID");
            entity.Property(e => e.Content).HasColumnType("ntext");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.DeletedByReceiver).HasDefaultValue(false);
            entity.Property(e => e.DeletedBySender).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.IsGroupMessage).HasDefaultValue(false);
            entity.Property(e => e.Like).HasDefaultValue(false);
            entity.Property(e => e.ReceiverId).HasColumnName("ReceiverID");
            entity.Property(e => e.ReplyToMessageId).HasColumnName("Reply_To_MessageID");
            entity.Property(e => e.SenderId).HasColumnName("SenderID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Sent");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.Receiver).WithMany(p => p.MessageReceivers)
                .HasForeignKey(d => d.ReceiverId)
                .HasConstraintName("FK__Messages__Receiv__0D7A0286");

            entity.HasOne(d => d.Sender).WithMany(p => p.MessageSenders)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Messages__Sender__0C85DE4D");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__20CF2E32F335644F");

            entity.Property(e => e.NotificationId).HasColumnName("NotificationID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.IsRead)
                .HasDefaultValue(false)
                .HasColumnName("Is_read");
            entity.Property(e => e.Message).HasColumnType("ntext");
            entity.Property(e => e.ReferenceId).HasColumnName("ReferenceID");
            entity.Property(e => e.Type)
                .HasMaxLength(50)
                .HasDefaultValue("message");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Notificat__UserI__72910220");
        });

        modelBuilder.Entity<PartnerFindingPost>(entity =>
        {
            entity.HasKey(e => e.PartnerFindingPostId).HasName("PK__PartnerF__943E30C53A1F8C4D");

            entity.ToTable("PartnerFindingPost");

            entity.Property(e => e.PartnerFindingPostId).HasColumnName("PartnerFindingPostID");
            entity.Property(e => e.CampusId).HasColumnName("CampusID");
            entity.Property(e => e.CreateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Create_at");
            entity.Property(e => e.IsDelete)
                .HasDefaultValue(false)
                .HasColumnName("Is_delete");
            entity.Property(e => e.MajorId).HasColumnName("MajorID");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("open");
            entity.Property(e => e.Title).HasMaxLength(255);
            entity.Property(e => e.UpdateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Update_at");

            entity.HasOne(d => d.Campus).WithMany(p => p.PartnerFindingPosts)
                .HasForeignKey(d => d.CampusId)
                .HasConstraintName("FK__PartnerFi__Campu__3B40CD36");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.PartnerFindingPosts)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PartnerFi__Creat__3D2915A8");

            entity.HasOne(d => d.Major).WithMany(p => p.PartnerFindingPosts)
                .HasForeignKey(d => d.MajorId)
                .HasConstraintName("FK__PartnerFi__Major__3C34F16F");
        });

        modelBuilder.Entity<PartnerFindingPostMember>(entity =>
        {
            entity.HasKey(e => e.PartnerFindingPostMemberId).HasName("PK__PartnerF__1C8123880CDD328D");

            entity.ToTable("PartnerFindingPostMember");

            entity.HasIndex(e => new { e.PartnerFindingPostId, e.UserId }, "UQ_PartnerFindingPost_User").IsUnique();

            entity.Property(e => e.PartnerFindingPostMemberId).HasColumnName("PartnerFindingPostMemberID");
            entity.Property(e => e.CreateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Create_at");
            entity.Property(e => e.PartnerFindingPostId).HasColumnName("PartnerFindingPostID");
            entity.Property(e => e.Role).HasMaxLength(50);
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("pending");
            entity.Property(e => e.UpdateAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Update_at");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.PartnerFindingPost).WithMany(p => p.PartnerFindingPostMembers)
                .HasForeignKey(d => d.PartnerFindingPostId)
                .HasConstraintName("FK__PartnerFi__Partn__43D61337");

            entity.HasOne(d => d.User).WithMany(p => p.PartnerFindingPostMembers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PartnerFi__UserI__44CA3770");
        });

        modelBuilder.Entity<Post>(entity =>
        {
            entity.HasKey(e => e.PostId).HasName("PK__Posts__AA12603889B2D7D3");

            entity.Property(e => e.PostId).HasColumnName("PostID");
            entity.Property(e => e.AccessModifier)
                .HasMaxLength(20)
                .HasColumnName("Access_modifier");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.DocumentId).HasColumnName("DocumentID");
            entity.Property(e => e.EventId).HasColumnName("EventID");
            entity.Property(e => e.GroupId).HasColumnName("GroupID");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.LikeCount)
                .HasDefaultValue(0)
                .HasColumnName("Like_count");
            entity.Property(e => e.SharedPostId).HasColumnName("SharedPostID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("active");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Document).WithMany(p => p.Posts)
                .HasForeignKey(d => d.DocumentId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Posts__DocumentI__4E53A1AA");

            entity.HasOne(d => d.Event).WithMany(p => p.Posts)
                .HasForeignKey(d => d.EventId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Posts__EventID__4F47C5E3");

            entity.HasOne(d => d.Group).WithMany(p => p.Posts)
                .HasForeignKey(d => d.GroupId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Posts__GroupID__4D5F7D71");

            entity.HasOne(d => d.SharedPost).WithMany(p => p.InverseSharedPost)
                .HasForeignKey(d => d.SharedPostId)
                .HasConstraintName("FK__Posts__SharedPos__503BEA1C");

            entity.HasOne(d => d.User).WithMany(p => p.Posts)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Posts__UserID__4C6B5938");
        });

        modelBuilder.Entity<PostImage>(entity =>
        {
            entity.HasKey(e => e.ImageId).HasName("PK__Post_Ima__7516F4EC6DF5D886");

            entity.ToTable("Post_Images");

            entity.Property(e => e.ImageId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ImageID");
            entity.Property(e => e.ArrangeOrder)
                .HasDefaultValue(1)
                .HasColumnName("Arrange_order");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .HasColumnName("Image_URL");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.IsPrimary)
                .HasDefaultValue(false)
                .HasColumnName("Is_primary");
            entity.Property(e => e.PostId).HasColumnName("PostID");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.Post).WithMany(p => p.PostImages)
                .HasForeignKey(d => d.PostId)
                .HasConstraintName("FK__Post_Imag__PostI__58D1301D");
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.ReportId).HasName("PK__Reports__D5BD48E537C13C8D");

            entity.Property(e => e.ReportId).HasColumnName("ReportID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.DocumentId).HasColumnName("DocumentID");
            entity.Property(e => e.GroupId).HasColumnName("GroupID");
            entity.Property(e => e.HandlerId).HasColumnName("HandlerID");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.ReporterId).HasColumnName("ReporterID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("pending");
            entity.Property(e => e.TargetId).HasColumnName("TargetID");
            entity.Property(e => e.TargetType).HasMaxLength(50);
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.Document).WithMany(p => p.Reports)
                .HasForeignKey(d => d.DocumentId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Reports__Documen__7C1A6C5A");

            entity.HasOne(d => d.Group).WithMany(p => p.Reports)
                .HasForeignKey(d => d.GroupId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Reports__GroupID__7B264821");

            entity.HasOne(d => d.Handler).WithMany(p => p.ReportHandlers)
                .HasForeignKey(d => d.HandlerId)
                .HasConstraintName("FK__Reports__Handler__7A3223E8");

            entity.HasOne(d => d.Reporter).WithMany(p => p.ReportReporters)
                .HasForeignKey(d => d.ReporterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Reports__Reporte__793DFFAF");
        });

        modelBuilder.Entity<Semester>(entity =>
        {
            entity.HasKey(e => e.SemesterId).HasName("PK__Semester__043301BD5466912C");

            entity.HasIndex(e => e.SemesterName, "UQ__Semester__24264086C8A0C736").IsUnique();

            entity.Property(e => e.SemesterId).HasColumnName("SemesterID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.SemesterName)
                .HasMaxLength(100)
                .HasColumnName("Semester_name");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Semesters)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK__Semesters__Creat__5CD6CB2B");
        });

        modelBuilder.Entity<Subject>(entity =>
        {
            entity.HasKey(e => e.SubjectId).HasName("PK__Subjects__AC1BA38863BB7CE1");

            entity.HasIndex(e => e.SubjectName, "UQ__Subjects__444F6987C85684E5").IsUnique();

            entity.Property(e => e.SubjectId).HasColumnName("SubjectID");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("Created_by");
            entity.Property(e => e.DeletedBy).HasColumnName("Deleted_by");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.MajorId).HasColumnName("MajorID");
            entity.Property(e => e.SemesterId).HasColumnName("SemesterID");
            entity.Property(e => e.SubjectName)
                .HasMaxLength(255)
                .HasColumnName("Subject_name");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("Updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Subjects)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK__Subjects__Create__656C112C");

            entity.HasOne(d => d.Major).WithMany(p => p.Subjects)
                .HasForeignKey(d => d.MajorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Subjects__MajorI__6383C8BA");

            entity.HasOne(d => d.Semester).WithMany(p => p.Subjects)
                .HasForeignKey(d => d.SemesterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Subjects__Semest__6477ECF3");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CCAC384B5409");

            entity.HasIndex(e => e.Username, "UQ__Users__536C85E437713A56").IsUnique();

            entity.HasIndex(e => e.StudentId, "UQ__Users__A2F4E9AD33F25881").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__Users__A9D105341C4F1EC6").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.CampusId).HasColumnName("CampusID");
            entity.Property(e => e.CoverPicture)
                .HasMaxLength(512)
                .HasColumnName("Cover_picture");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Created_at");
            entity.Property(e => e.DateOfBirth).HasColumnName("Date_of_birth");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("Full_name");
            entity.Property(e => e.Gender).HasMaxLength(10);
            entity.Property(e => e.IsAlumni)
                .HasDefaultValue(false)
                .HasColumnName("Is_Alumni");
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false)
                .HasColumnName("Is_deleted");
            entity.Property(e => e.LoginAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Login_at");
            entity.Property(e => e.LogoutAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Logout_at");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("Phone_number");
            entity.Property(e => e.ProfilePicture)
                .HasMaxLength(512)
                .HasColumnName("Profile_picture");
            entity.Property(e => e.StudentId)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Student_ID");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Updated_at");
            entity.Property(e => e.Username)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
