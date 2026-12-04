using graduation_project_backend.Models.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class SessionLibraryItemConfiguration : IEntityTypeConfiguration<SessionLibraryItem>
{
    public void Configure(EntityTypeBuilder<SessionLibraryItem> builder)
    {
        builder.HasKey(item => new { item.StudySessionId, item.LibraryItemId });

        builder.Property(item => item.AddedAtUtc)
            .IsRequired();

        builder.HasIndex(item => new { item.StudySessionId, item.AddedAtUtc });

        builder.HasOne(item => item.StudySession)
            .WithMany()
            .HasForeignKey(item => item.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.LibraryItem)
            .WithMany()
            .HasForeignKey(item => item.LibraryItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
