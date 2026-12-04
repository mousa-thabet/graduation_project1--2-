using graduation_project_backend.Models.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class UserLibraryItemConfiguration : IEntityTypeConfiguration<UserLibraryItem>
{
    public void Configure(EntityTypeBuilder<UserLibraryItem> builder)
    {
        builder.HasKey(item => new { item.UserId, item.LibraryItemId });

        builder.Property(item => item.AddedAtUtc)
            .IsRequired();

        builder.HasIndex(item => new { item.UserId, item.AddedAtUtc });

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.LibraryItem)
            .WithMany()
            .HasForeignKey(item => item.LibraryItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
