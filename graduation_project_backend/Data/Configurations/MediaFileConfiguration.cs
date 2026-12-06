using graduation_project_backend.Models.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.HasKey(mediaFile => mediaFile.Id);

        builder.Property(mediaFile => mediaFile.Visibility)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(mediaFile => mediaFile.Purpose)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(mediaFile => mediaFile.StorageKey)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(mediaFile => mediaFile.OriginalFileName)
            .HasMaxLength(260)
            .IsRequired();

        builder.Property(mediaFile => mediaFile.ContentType)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(mediaFile => mediaFile.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(mediaFile => mediaFile.StorageKey)
            .IsUnique();

        builder.HasIndex(mediaFile => new { mediaFile.OwnerUserId, mediaFile.CreatedAtUtc })
            .HasFilter("[DeletedAtUtc] IS NULL");

        builder.HasIndex(mediaFile => new { mediaFile.OwnerUserId, mediaFile.Purpose, mediaFile.CreatedAtUtc })
            .HasFilter("[DeletedAtUtc] IS NULL");

        builder.HasOne(mediaFile => mediaFile.OwnerUser)
            .WithMany()
            .HasForeignKey(mediaFile => mediaFile.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_SizeBytes",
            "[SizeBytes] > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_DurationSeconds",
            "[DurationSeconds] IS NULL OR [DurationSeconds] > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_StorageKey",
            "LEN(LTRIM(RTRIM([StorageKey]))) > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_OriginalFileName",
            "LEN(LTRIM(RTRIM([OriginalFileName]))) > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_ContentType",
            "LEN(LTRIM(RTRIM([ContentType]))) > 0"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_DeletedAtUtc",
            "[DeletedAtUtc] IS NULL OR [DeletedAtUtc] >= [CreatedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_Visibility",
            "[Visibility] IN ('Private', 'Public')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_Purpose",
            "[Purpose] IN ('General', 'Avatar', 'ProfileCover', 'PostAttachment', 'LiveThumbnail', 'BadgeProof', 'ExamQuestionImage', 'CourseLessonVideo', 'LibraryAsset')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_MediaFiles_BadgeProofPrivate",
            "[Purpose] <> 'BadgeProof' OR [Visibility] = 'Private'"));
    }
}
