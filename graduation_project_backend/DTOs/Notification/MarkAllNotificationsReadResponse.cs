namespace graduation_project_backend.DTOs.Notification;

public sealed class MarkAllNotificationsReadResponse
{
    public int MarkedCount { get; init; }
    public DateTime ReadAtUtc { get; init; }
}
