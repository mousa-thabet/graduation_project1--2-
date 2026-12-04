using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudySessionSegmentConfiguration : IEntityTypeConfiguration<StudySessionSegment>
{
    public void Configure(EntityTypeBuilder<StudySessionSegment> builder)
    {
        builder.HasKey(segment => segment.Id);

        builder.Property(segment => segment.Kind)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(segment => segment.CompletionState)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(segment => segment.SoundIdsJson)
            .HasMaxLength(2000);

        builder.Property(segment => segment.StartedAtUtc)
            .IsRequired();

        builder.Property(segment => segment.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(segment => new { segment.StudySessionId, segment.Sequence })
            .IsUnique();

        builder.HasAlternateKey(segment => new { segment.StudySessionId, segment.Id });

        builder.HasIndex(segment => new { segment.StudySessionId, segment.StartedAtUtc });

        builder.HasOne(segment => segment.StudySession)
            .WithMany(session => session.Segments)
            .HasForeignKey(segment => segment.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_Kind",
            "[Kind] IN ('Study', 'Break')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_CompletionState",
            "[CompletionState] IN ('InProgress', 'Completed', 'Skipped', 'Interrupted')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_Lifecycle",
            "([CompletionState] = 'InProgress' AND [EndedAtUtc] IS NULL) OR " +
            "([CompletionState] IN ('Completed', 'Skipped', 'Interrupted') AND [EndedAtUtc] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_Sequence",
            "[Sequence] >= 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_PlannedMinutes",
            "[PlannedMinutes] BETWEEN 5 AND 180"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_ActualSeconds",
            "[ActualSeconds] >= 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_DateRange",
            "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionSegments_SoundIdsJson",
            "[SoundIdsJson] IS NULL OR ISJSON([SoundIdsJson]) = 1"));
    }
}
