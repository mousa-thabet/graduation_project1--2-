using graduation_project_backend.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class StudyRoomParticipantConfiguration : IEntityTypeConfiguration<StudyRoomParticipant>
{
    public void Configure(EntityTypeBuilder<StudyRoomParticipant> builder)
    {
        builder.HasKey(participant => participant.Id);

        builder.Property(participant => participant.Role)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(participant => participant.JoinedAtUtc)
            .IsRequired();

        builder.Property(participant => participant.LastHeartbeatAtUtc)
            .IsRequired();

        builder.Property(participant => participant.IsCameraEnabled)
            .IsRequired();

        builder.Property(participant => participant.IsMicrophoneEnabled)
            .IsRequired();

        builder.Property(participant => participant.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(participant => new { participant.StudyRoomId, participant.UserId })
            .IsUnique()
            .HasFilter("[LeftAtUtc] IS NULL");

        builder.HasIndex(participant => new { participant.StudyRoomId, participant.Role });
        builder.HasIndex(participant => new { participant.UserId, participant.JoinedAtUtc });
        builder.HasIndex(participant => new { participant.StudyRoomId, participant.LastHeartbeatAtUtc });

        builder.HasOne(participant => participant.StudyRoom)
            .WithMany(room => room.Participants)
            .HasForeignKey(participant => participant.StudyRoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(participant => participant.User)
            .WithMany()
            .HasForeignKey(participant => participant.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRoomParticipants_Role",
            "[Role] IN ('Host', 'Participant', 'Viewer')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRoomParticipants_LeftDate",
            "[LeftAtUtc] IS NULL OR [LeftAtUtc] >= [JoinedAtUtc]"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_StudyRoomParticipants_Heartbeat",
            "[LastHeartbeatAtUtc] >= [JoinedAtUtc]"));
    }
}
