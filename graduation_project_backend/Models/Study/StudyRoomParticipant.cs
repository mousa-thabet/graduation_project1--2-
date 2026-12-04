using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Study;

public sealed class StudyRoomParticipant
{
    public Guid Id { get; set; }
    public Guid StudyRoomId { get; set; }
    public Guid UserId { get; set; }
    public StudyRoomParticipantRole Role { get; set; }
    public DateTime JoinedAtUtc { get; set; }
    public DateTime? LeftAtUtc { get; set; }
    public DateTime LastHeartbeatAtUtc { get; set; }
    public bool IsCameraEnabled { get; set; }
    public bool IsMicrophoneEnabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public StudyRoom StudyRoom { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
