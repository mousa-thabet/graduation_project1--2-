namespace graduation_project_backend.DTOs.Study;

public sealed class StudyRoomMessageResponse
{
    public Guid Id { get; init; }
    public Guid StudyRoomId { get; init; }
    public StudyRoomUserSummaryResponse? Author { get; init; }
    public string Text { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}
