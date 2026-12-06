namespace graduation_project_backend.DTOs.Study;

public sealed class JoinStudyRoomRequest
{
    public bool IsCameraEnabled { get; init; }
    public bool IsMicrophoneEnabled { get; init; }
}
