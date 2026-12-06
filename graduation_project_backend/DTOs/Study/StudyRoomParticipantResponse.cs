namespace graduation_project_backend.DTOs.Study;

public sealed class StudyRoomParticipantResponse
{
    public Guid Id { get; init; }
    public Guid StudyRoomId { get; init; }
    public StudyRoomUserSummaryResponse User { get; init; } = null!;
    public string Role { get; init; } = string.Empty;
    public bool IsCameraEnabled { get; init; }
    public bool IsMicrophoneEnabled { get; init; }
    public DateTime JoinedAtUtc { get; init; }
    public DateTime LastHeartbeatAtUtc { get; init; }
}
