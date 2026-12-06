namespace graduation_project_backend.DTOs.Notification;

public sealed class NotificationActorResponse
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
}
