using graduation_project_backend.Models.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class LibraryItemConfiguration : IEntityTypeConfiguration<LibraryItem>
{
    public void Configure(EntityTypeBuilder<LibraryItem> builder)
    {
        builder.HasKey(item => item.Id);

        builder.Property(item => item.MediaType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(item => item.Source)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(item => item.ReviewStatus)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(item => item.NameAr)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(item => item.NameEn)
            .HasMaxLength(40);

        builder.Property(item => item.DescriptionAr)
            .HasMaxLength(1000);

        builder.Property(item => item.DescriptionEn)
            .HasMaxLength(1000);

        builder.Property(item => item.ReviewReason)
            .HasMaxLength(500);

        builder.Property(item => item.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(item => item.MediaFileId);

        builder.HasIndex(item => new { item.OwnerUserId, item.ReviewStatus });
        builder.HasIndex(item => new { item.Source, item.ReviewStatus });

        builder.HasOne(item => item.MediaFile)
            .WithMany()
            .HasForeignKey(item => item.MediaFileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.OwnerUser)
            .WithMany()
            .HasForeignKey(item => item.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_MediaType",
            "[MediaType] IN ('Sound', 'Scene')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_Source",
            "[Source] IN ('Official', 'User')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_ReviewStatus",
            "[ReviewStatus] IN ('Pending', 'Approved', 'Rejected')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_Names",
            "LEN(LTRIM(RTRIM([NameAr]))) > 0 AND " +
            "([NameEn] IS NULL OR LEN(LTRIM(RTRIM([NameEn]))) > 0)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_SourceOwner",
            "([Source] = 'Official' AND [OwnerUserId] IS NULL) OR " +
            "([Source] = 'User' AND [OwnerUserId] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_ReviewLifecycle",
            "([ReviewStatus] = 'Pending' AND [ReviewedAtUtc] IS NULL) OR " +
            "([ReviewStatus] IN ('Approved', 'Rejected') AND [ReviewedAtUtc] IS NOT NULL)"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_LibraryItems_ReviewReason",
            "[ReviewStatus] = 'Rejected' OR [ReviewReason] IS NULL"));
    }
}
