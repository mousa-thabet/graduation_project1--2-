using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudyRoomMessageConfiguration : IEntityTypeConfiguration<StudyRoomMessage>
{
    public void Configure(EntityTypeBuilder<StudyRoomMessage> builder)
    {
        builder.HasKey(message => message.Id);

        builder.Property(message => message.StudyRoomId)
            .IsRequired();

        builder.Property(message => message.AuthorId)
            .IsRequired();

        builder.Property(message => message.Text)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(message => message.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(message => new
        {
            message.StudyRoomId,
            message.CreatedAtUtc,
            message.Id
        });

        builder.HasIndex(message => new { message.AuthorId, message.CreatedAtUtc });

        builder.HasOne(message => message.StudyRoom)
            .WithMany()
            .HasForeignKey(message => message.StudyRoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(message => message.Author)
            .WithMany()
            .HasForeignKey(message => message.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRoomMessages_Text",
            "LEN(LTRIM(RTRIM([Text]))) > 0"));
    }
}
