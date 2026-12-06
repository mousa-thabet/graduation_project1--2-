using graduation_project_backend.Models.Notification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Type)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(notification => notification.Section)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(notification => notification.Title)
            .HasMaxLength(200);

        builder.Property(notification => notification.I18nKey)
            .HasMaxLength(128);

        builder.Property(notification => notification.Link)
            .HasMaxLength(512);

        builder.Property(notification => notification.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(notification => new
        {
            notification.RecipientId,
            notification.CreatedAtUtc,
            notification.Id
        });

        builder.HasIndex(notification => new
        {
            notification.RecipientId,
            notification.CreatedAtUtc
        })
            .HasFilter("[ReadAtUtc] IS NULL");

        builder.HasIndex(notification => notification.ActorId)
            .HasFilter("[ActorId] IS NOT NULL");

        builder.HasIndex(notification => notification.PostId)
            .HasFilter("[PostId] IS NOT NULL");

        builder.HasIndex(notification => notification.CommentId)
            .HasFilter("[CommentId] IS NOT NULL");

        builder.HasIndex(notification => notification.StudyRoomId)
            .HasFilter("[StudyRoomId] IS NOT NULL");

        builder.HasIndex(notification => new
        {
            notification.RecipientId,
            notification.ActorId,
            notification.Type,
            notification.PostId
        })
            .IsUnique()
            .HasFilter("[ActorId] IS NOT NULL AND [PostId] IS NOT NULL AND [CommentId] IS NULL");

        builder.HasIndex(notification => new
        {
            notification.RecipientId,
            notification.ActorId,
            notification.Type,
            notification.CommentId
        })
            .IsUnique()
            .HasFilter("[ActorId] IS NOT NULL AND [CommentId] IS NOT NULL");

        builder.HasOne(notification => notification.Recipient)
            .WithMany()
            .HasForeignKey(notification => notification.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(notification => notification.Actor)
            .WithMany()
            .HasForeignKey(notification => notification.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(notification => notification.Post)
            .WithMany()
            .HasForeignKey(notification => notification.PostId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(notification => notification.Comment)
            .WithMany()
            .HasForeignKey(notification => notification.CommentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(notification => notification.StudyRoom)
            .WithMany()
            .HasForeignKey(notification => notification.StudyRoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Notifications_Type",
            "[Type] IN ('PostLike', 'PostComment', 'CommentReply', 'CommentLike', 'PollVote')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Notifications_Section",
            "[Section] IN ('Study', 'Social')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Notifications_ReadAtUtc",
            "[ReadAtUtc] IS NULL OR [ReadAtUtc] >= [CreatedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Notifications_ContextTarget",
            "([StudyRoomId] IS NULL OR ([PostId] IS NULL AND [CommentId] IS NULL)) AND ([CommentId] IS NULL OR [PostId] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Notifications_NonEmptyTextFields",
            "([Title] IS NULL OR LEN(LTRIM(RTRIM([Title]))) > 0) AND " +
            "([I18nKey] IS NULL OR LEN(LTRIM(RTRIM([I18nKey]))) > 0) AND " +
            "([Link] IS NULL OR LEN(LTRIM(RTRIM([Link]))) > 0)"));
    }
}
