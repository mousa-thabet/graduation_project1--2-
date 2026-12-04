using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudySessionConfiguration : IEntityTypeConfiguration<StudySession>
{
    public void Configure(EntityTypeBuilder<StudySession> builder)
    {
        builder.HasKey(session => session.Id);

        builder.Property(session => session.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(session => session.Goal)
            .HasMaxLength(80);

        builder.Property(session => session.SceneId)
            .HasMaxLength(100);

        builder.Property(session => session.TimeZoneId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(session => session.PlanSegmentsJson)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(session => session.StartedAtUtc)
            .IsRequired();

        builder.Property(session => session.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(session => new { session.UserId, session.StartedAtUtc });

        builder.HasIndex(session => new { session.UserId, session.Status })
            .HasFilter("[Status] IN ('Running', 'Paused')");

        builder.HasIndex(session => session.UserId)
            .IsUnique()
            .HasFilter("[Status] IN ('Running', 'Paused')");

        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessions_Status",
            "[Status] IN ('Running', 'Paused', 'Completed', 'Abandoned')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessions_DateRange",
            "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessions_Lifecycle",
            "([Status] IN ('Running', 'Paused') AND [EndedAtUtc] IS NULL) OR " +
            "([Status] IN ('Completed', 'Abandoned') AND [EndedAtUtc] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessions_PlanSegmentsJson",
            "ISJSON([PlanSegmentsJson]) = 1"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessions_TimeZoneId",
            "LEN(LTRIM(RTRIM([TimeZoneId]))) > 0"));
    }
}
