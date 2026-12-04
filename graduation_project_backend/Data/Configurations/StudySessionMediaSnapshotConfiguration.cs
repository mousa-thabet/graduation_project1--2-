using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudySessionMediaSnapshotConfiguration : IEntityTypeConfiguration<StudySessionMediaSnapshot>
{
    public void Configure(EntityTypeBuilder<StudySessionMediaSnapshot> builder)
    {
        builder.HasKey(snapshot => snapshot.Id);

        builder.Property(snapshot => snapshot.MediaType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(snapshot => snapshot.Source)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(snapshot => snapshot.UsageKind)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(snapshot => snapshot.NameArSnapshot)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(snapshot => snapshot.NameEnSnapshot)
            .HasMaxLength(40);

        builder.Property(snapshot => snapshot.StorageKeySnapshot)
            .HasMaxLength(512);

        builder.Property(snapshot => snapshot.BuiltInKey)
            .HasMaxLength(200);

        builder.Property(snapshot => snapshot.CapturedAtUtc)
            .IsRequired();

        builder.HasOne(snapshot => snapshot.StudySession)
            .WithMany(session => session.MediaSnapshots)
            .HasForeignKey(snapshot => snapshot.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(snapshot => snapshot.StudySessionSegment)
            .WithMany(segment => segment.MediaSnapshots)
            .HasForeignKey(snapshot => new { snapshot.StudySessionId, snapshot.StudySessionSegmentId })
            .HasPrincipalKey(segment => new { segment.StudySessionId, StudySessionSegmentId = segment.Id })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(snapshot => snapshot.LibraryItem)
            .WithMany()
            .HasForeignKey(snapshot => snapshot.LibraryItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(snapshot => snapshot.MediaFile)
            .WithMany()
            .HasForeignKey(snapshot => snapshot.MediaFileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(snapshot => new { snapshot.StudySessionId, snapshot.StudySessionSegmentId });
        builder.HasIndex(snapshot => snapshot.LibraryItemId);
        builder.HasIndex(snapshot => snapshot.MediaFileId);
        builder.HasIndex(snapshot => snapshot.StorageKeySnapshot);
        builder.HasIndex(snapshot => new { snapshot.StudySessionId, snapshot.UsageKind });

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_MediaType",
            "[MediaType] IN ('Sound', 'Scene')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_Source",
            "[Source] IN ('Official', 'User', 'BuiltIn')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_UsageKind",
            "[UsageKind] IN ('Started', 'Used')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_Name",
            "LEN(LTRIM(RTRIM([NameArSnapshot]))) > 0 AND " +
            "([NameEnSnapshot] IS NULL OR LEN(LTRIM(RTRIM([NameEnSnapshot]))) > 0)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_DateRange",
            "[EndedAtUtc] IS NULL OR [StartedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_ExternalReference",
            "[MediaFileId] IS NULL OR [StorageKeySnapshot] IS NOT NULL"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_BuiltInReference",
            "[Source] <> 'BuiltIn' OR [BuiltInKey] IS NOT NULL"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_MediaReference",
            "[LibraryItemId] IS NOT NULL OR [MediaFileId] IS NOT NULL OR [BuiltInKey] IS NOT NULL"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_SceneSegment",
            "[MediaType] <> 'Scene' OR [StudySessionSegmentId] IS NULL"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_SoundSegment",
            "[MediaType] <> 'Sound' OR [StudySessionSegmentId] IS NOT NULL"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudySessionMediaSnapshots_UsageLifecycle",
            "([UsageKind] = 'Started' AND [StartedAtUtc] IS NOT NULL AND [EndedAtUtc] IS NULL) OR " +
            "([UsageKind] = 'Used' AND [StartedAtUtc] IS NOT NULL)"));
    }
}
