using graduation_project_backend.Data;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Notification;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

internal static class NotificationStagingHelper
{
    private const int MaxTitleLength = 200;

    /// <summary>
    /// Stages a post- or comment-scoped notification in <paramref name="dbContext"/> when
    /// self-notification, active-recipient, mutual-block, comment/post consistency, and
    /// deduplication checks all pass.
    /// </summary>
    public static async Task<Notification?> TryStagePostNotificationAsync(
        ApplicationDbContext dbContext,
        Guid recipientId,
        Guid actorId,
        NotificationType type,
        PostSection postSection,
        Guid postId,
        Guid? commentId,
        string? rawTitle,
        CancellationToken cancellationToken)
    {
        if (recipientId == Guid.Empty
            || actorId == Guid.Empty
            || postId == Guid.Empty
            || recipientId == actorId)
        {
            return null;
        }

        var recipientActive = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Id == recipientId && user.IsActive && !user.IsDeleted, cancellationToken);

        if (!recipientActive)
        {
            return null;
        }

        var hasActiveBlock = await dbContext.Blocks
            .AsNoTracking()
            .AnyAsync(
                block => block.RemovedAtUtc == null
                    && ((block.BlockerId == recipientId && block.BlockedUserId == actorId)
                        || (block.BlockerId == actorId && block.BlockedUserId == recipientId)),
                cancellationToken);

        if (hasActiveBlock)
        {
            return null;
        }

        if (commentId.HasValue)
        {
            if (commentId.Value == Guid.Empty)
            {
                return null;
            }

            var localComment = dbContext.Comments.Local.FirstOrDefault(item => item.Id == commentId.Value);
            if (localComment is not null)
            {
                if (localComment.PostId != postId || localComment.DeletedAtUtc != null)
                {
                    return null;
                }
            }
            else
            {
                var commentMatchesPost = await dbContext.Comments
                    .AsNoTracking()
                    .AnyAsync(
                        item => item.Id == commentId.Value
                            && item.PostId == postId
                            && item.DeletedAtUtc == null,
                        cancellationToken);

                if (!commentMatchesPost)
                {
                    return null;
                }
            }
        }

        if (await HasDuplicateNotificationAsync(
            dbContext,
            recipientId,
            actorId,
            type,
            postId,
            commentId,
            cancellationToken))
        {
            return null;
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipientId,
            ActorId = actorId,
            Type = type,
            Section = postSection == PostSection.Study
                ? NotificationSection.Study
                : NotificationSection.Social,
            Title = NormalizeSnippet(rawTitle),
            I18nKey = GetI18nKey(type),
            Link = postSection == PostSection.Study
                ? $"/study/post/{postId}"
                : $"/community/post/{postId}",
            PostId = postId,
            CommentId = commentId,
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Notifications.Add(notification);
        return notification;
    }

    public static Task<bool> HasDuplicateNotificationAsync(
        ApplicationDbContext dbContext,
        Guid recipientId,
        Guid actorId,
        NotificationType type,
        Guid postId,
        Guid? commentId,
        CancellationToken cancellationToken)
    {
        return commentId.HasValue
            ? dbContext.Notifications
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.RecipientId == recipientId
                        && existing.ActorId == actorId
                        && existing.Type == type
                        && existing.CommentId == commentId.Value,
                    cancellationToken)
            : dbContext.Notifications
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.RecipientId == recipientId
                        && existing.ActorId == actorId
                        && existing.Type == type
                        && existing.PostId == postId
                        && existing.CommentId == null,
                    cancellationToken);
    }

    private static string? NormalizeSnippet(string? rawTitle)
    {
        if (string.IsNullOrWhiteSpace(rawTitle))
        {
            return null;
        }

        var compact = string.Join(' ', rawTitle.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(compact))
        {
            return null;
        }

        return compact.Length <= MaxTitleLength
            ? compact
            : $"{compact[..(MaxTitleLength - 1)]}…";
    }

    private static string GetI18nKey(NotificationType type)
    {
        return type switch
        {
            NotificationType.PostLike => "notifications.types.postLike",
            NotificationType.PostComment => "notifications.types.postComment",
            NotificationType.CommentReply => "notifications.types.commentReply",
            NotificationType.CommentLike => "notifications.types.commentLike",
            NotificationType.PollVote => "notifications.types.pollVote",
            _ => "notifications.types.general"
        };
    }
}
