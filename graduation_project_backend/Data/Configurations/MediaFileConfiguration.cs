using graduation_project_backend.Models.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.HasKey(mediaFile => mediaFile.Id);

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
    }
}
