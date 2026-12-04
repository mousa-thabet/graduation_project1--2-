using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudyRoomConfiguration : IEntityTypeConfiguration<StudyRoom>
{
    public void Configure(EntityTypeBuilder<StudyRoom> builder)
    {
        builder.HasKey(room => room.Id);

        builder.Property(room => room.Title)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(room => room.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(room => room.StartedAtUtc)
            .IsRequired();

        builder.Property(room => room.FocusMinutes)
            .IsRequired();

        builder.Property(room => room.BreakMinutes)
            .IsRequired();

        builder.Property(room => room.IsRecorded)
            .IsRequired();

        builder.Property(room => room.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(room => new { room.Status, room.StartedAtUtc })
            .HasFilter("[Status] = 'Live'");

        builder.HasIndex(room => new { room.HostUserId, room.StartedAtUtc });

        builder.HasOne(room => room.HostUser)
            .WithMany()
            .HasForeignKey(room => room.HostUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRooms_Status",
            "[Status] IN ('Live', 'Ended')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRooms_Title",
            "LEN(LTRIM(RTRIM([Title]))) > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRooms_DateRange",
            "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRooms_Lifecycle",
            "([Status] = 'Live' AND [EndedAtUtc] IS NULL) OR " +
            "([Status] = 'Ended' AND [EndedAtUtc] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRooms_FocusBreakPlan",
            "([FocusMinutes] = 25 AND [BreakMinutes] = 5) OR " +
            "([FocusMinutes] = 50 AND [BreakMinutes] = 10) OR " +
            "([FocusMinutes] = 90 AND [BreakMinutes] = 15)"));
    }
}
