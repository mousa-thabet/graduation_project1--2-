using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Notification;
using graduation_project_backend.Models.Notification;

namespace graduation_project_backend.Services.Interfaces;

public interface INotificationService
{
    Task<PagedResponse<NotificationResponse>> GetMyNotificationsAsync(
        Guid userId,
        int page,
        int pageSize,
        NotificationSection? section = null,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationResponse?> GetByIdAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<NotificationResponse?> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<MarkAllNotificationsReadResponse> MarkAllAsReadAsync(
        Guid userId,
        NotificationSection? section = null,
        CancellationToken cancellationToken = default);
}
