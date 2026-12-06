namespace graduation_project_backend.DTOs.Study;

public sealed class StudyRoomSummaryResponse
{
    public Guid Id { get; init; }
    public StudyRoomUserSummaryResponse Host { get; init; } = null!;
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int FocusMinutes { get; init; }
    public int BreakMinutes { get; init; }
    public bool IsRecorded { get; init; }
    public int ActiveParticipantCount { get; init; }
    public bool IsParticipant { get; init; }
    public string? MyRole { get; init; }
    public DateTime StartedAtUtc { get; init; }
    public DateTime? EndedAtUtc { get; init; }
}
