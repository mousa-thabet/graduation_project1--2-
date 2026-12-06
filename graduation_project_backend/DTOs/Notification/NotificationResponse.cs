namespace graduation_project_backend.DTOs.Notification;

public sealed class NotificationResponse
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Section { get; init; } = string.Empty;
    public NotificationActorResponse? Actor { get; init; }
    public string? Title { get; init; }
    public string? I18nKey { get; init; }
    public string? Link { get; init; }
    public Guid? PostId { get; init; }
    public Guid? CommentId { get; init; }
    public Guid? StudyRoomId { get; init; }
    public bool IsRead { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? ReadAtUtc { get; init; }
}
