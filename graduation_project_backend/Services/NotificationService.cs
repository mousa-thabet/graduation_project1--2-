using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Notification;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class NotificationService : INotificationService
{
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Notification, NotificationResponse>> NotificationSelector =
        notification => new NotificationResponse
        {
            Id = notification.Id,
            Type = notification.Type.ToString(),
            Section = notification.Section.ToString(),
            Actor = notification.Actor != null
                && notification.Actor.IsActive
                && !notification.Actor.IsDeleted
                ? new NotificationActorResponse
                {
                    Id = notification.Actor.Id,
                    UserName = notification.Actor.UserName ?? string.Empty,
                    DisplayName = notification.Actor.DisplayName,
                    AvatarMediaId = notification.Actor.AvatarMediaId
                }
                : null,
            Title = notification.Title,
            I18nKey = notification.I18nKey,
            Link = notification.Link,
            PostId = notification.PostId,
            CommentId = notification.CommentId,
            StudyRoomId = notification.StudyRoomId,
            IsRead = notification.ReadAtUtc != null,
            CreatedAtUtc = notification.CreatedAtUtc,
            ReadAtUtc = notification.ReadAtUtc
        };

    public NotificationService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResponse<NotificationResponse>> GetMyNotificationsAsync(
        Guid userId,
        int page,
        int pageSize,
        NotificationSection? section = null,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        var query = VisibleNotificationsQuery(userId).AsNoTracking();

        if (section.HasValue)
        {
            query = query.Where(notification => notification.Section == section.Value);
        }

        if (unreadOnly == true)
        {
            query = query.Where(notification => notification.ReadAtUtc == null);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(notification => notification.CreatedAtUtc)
                .ThenByDescending(notification => notification.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(NotificationSelector)
                .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new PagedResponse<NotificationResponse>
        {
            Items = items,
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = normalizedPage < totalPages,
            HasPreviousPage = normalizedPage > 1 && totalPages > 0
        };
    }

    public Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return VisibleNotificationsQuery(userId)
            .AsNoTracking()
            .CountAsync(notification => notification.ReadAtUtc == null, cancellationToken);
    }

    public Task<NotificationResponse?> GetByIdAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        return VisibleNotificationsQuery(userId)
            .AsNoTracking()
            .Where(notification => notification.Id == notificationId)
            .Select(NotificationSelector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<NotificationResponse?> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await VisibleNotificationsQuery(userId)
            .FirstOrDefaultAsync(item => item.Id == notificationId, cancellationToken);

        if (notification is null)
        {
            return null;
        }

        if (!notification.ReadAtUtc.HasValue)
        {
            notification.ReadAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return await VisibleNotificationsQuery(userId)
            .AsNoTracking()
            .Where(item => item.Id == notificationId)
            .Select(NotificationSelector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<MarkAllNotificationsReadResponse> MarkAllAsReadAsync(
        Guid userId,
        NotificationSection? section = null,
        CancellationToken cancellationToken = default)
    {
        var query = VisibleNotificationsQuery(userId)
            .Where(notification => notification.ReadAtUtc == null);

        if (section.HasValue)
        {
            query = query.Where(notification => notification.Section == section.Value);
        }

        var readAtUtc = DateTime.UtcNow;
        var markedCount = await query.ExecuteUpdateAsync(
            setters => setters.SetProperty(notification => notification.ReadAtUtc, readAtUtc),
            cancellationToken);

        return new MarkAllNotificationsReadResponse
        {
            MarkedCount = markedCount,
            ReadAtUtc = readAtUtc
        };
    }

    private IQueryable<Notification> VisibleNotificationsQuery(Guid recipientId)
    {
        return _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId
                && (!notification.ActorId.HasValue
                    || !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == recipientId && block.BlockedUserId == notification.ActorId.Value)
                            || (block.BlockerId == notification.ActorId.Value && block.BlockedUserId == recipientId))))
                && (!notification.PostId.HasValue
                    || (notification.Post != null
                        && notification.Post.DeletedAtUtc == null
                        && notification.Post.ModeratedAtUtc == null
                        && (notification.Post.CommunityId == null
                            || (notification.Post.Community!.IsActive
                                && (notification.Post.BranchId == null || notification.Post.Branch!.IsActive)))
                        && !_dbContext.Blocks.Any(block =>
                            block.RemovedAtUtc == null
                            && ((block.BlockerId == recipientId && block.BlockedUserId == notification.Post.AuthorId)
                                || (block.BlockerId == notification.Post.AuthorId && block.BlockedUserId == recipientId)))))
                && (!notification.CommentId.HasValue
                    || (notification.Comment != null
                        && notification.Comment.DeletedAtUtc == null
                        && notification.Comment.PostId == notification.PostId))
                && (!notification.StudyRoomId.HasValue
                    || notification.StudyRoom != null));
    }
}
