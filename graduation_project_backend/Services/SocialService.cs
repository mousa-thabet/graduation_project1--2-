using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Models.Social;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class SocialService : ISocialService
{
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Post, bool>> VisiblePostFilter =
        post => post.DeletedAtUtc == null
            && post.ModeratedAtUtc == null
            && (post.CommunityId == null
                || (post.Community!.IsActive && (post.BranchId == null || post.Branch!.IsActive)));

    public SocialService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PostLikeToggleResponse?> TogglePostLikeAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default)
    {
        var postTarget = await _dbContext.Posts
            .AsNoTracking()
            .Where(VisiblePostFilter)
            .Where(post => post.Id == postId)
            .Select(post => new
            {
                post.Id,
                post.AuthorId,
                post.Section,
                post.Text
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (postTarget is null)
        {
            return null;
        }

        var isLiked = await ToggleRelationAsync(
            _dbContext.PostLikes,
            like => like.PostId == postId && like.UserId == userId,
            () => new PostLike
            {
                Id = Guid.NewGuid(),
                PostId = postId,
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            },
            () => NotificationStagingHelper.TryStagePostNotificationAsync(
                _dbContext,
                postTarget.AuthorId,
                userId,
                NotificationType.PostLike,
                postTarget.Section,
                postTarget.Id,
                commentId: null,
                postTarget.Text,
                cancellationToken),
            cancellationToken);

        var likeCount = await _dbContext.PostLikes
            .AsNoTracking()
            .CountAsync(like => like.PostId == postId, cancellationToken);

        return new PostLikeToggleResponse
        {
            PostId = postId,
            IsLiked = isLiked,
            LikeCount = likeCount
        };
    }

    public async Task<PostLikesResponse?> GetPostLikesAsync(
        Guid postId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsPostVisibleAsync(postId, cancellationToken))
        {
            return null;
        }

        var users = await _dbContext.PostLikes
            .AsNoTracking()
            .Where(like => like.PostId == postId && like.User.IsActive && !like.User.IsDeleted)
            .OrderByDescending(like => like.CreatedAtUtc)
            .ThenByDescending(like => like.Id)
            .Select(like => new PostLikeUserResponse
            {
                UserId = like.UserId,
                UserName = like.User.UserName ?? string.Empty,
                DisplayName = like.User.DisplayName,
                AvatarMediaId = like.User.AvatarMediaId,
                LikedAtUtc = like.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PostLikesResponse
        {
            PostId = postId,
            LikeCount = users.Count,
            Users = users
        };
    }

    public async Task<PostSaveToggleResponse?> TogglePostSaveAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsPostVisibleAsync(postId, cancellationToken))
        {
            return null;
        }

        var isSaved = await ToggleRelationAsync(
            _dbContext.PostSaves,
            save => save.PostId == postId && save.UserId == userId,
            () => new PostSave
            {
                Id = Guid.NewGuid(),
                PostId = postId,
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            },
            stageNotification: null,
            cancellationToken);

        var saveCount = await _dbContext.PostSaves
            .AsNoTracking()
            .CountAsync(save => save.PostId == postId, cancellationToken);

        return new PostSaveToggleResponse
        {
            PostId = postId,
            IsSaved = isSaved,
            SaveCount = saveCount
        };
    }

    public async Task<PagedResponse<SavedPostResponse>> GetSavedPostsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        var query = _dbContext.PostSaves
            .AsNoTracking()
            .Where(save => save.UserId == userId
                && save.Post.DeletedAtUtc == null
                && save.Post.ModeratedAtUtc == null
                && (save.Post.CommunityId == null
                    || (save.Post.Community!.IsActive
                        && (save.Post.BranchId == null || save.Post.Branch!.IsActive))));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(save => save.CreatedAtUtc)
                .ThenByDescending(save => save.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(save => new SavedPostResponse
                {
                    SaveId = save.Id,
                    SavedAtUtc = save.CreatedAtUtc,
                    PostId = save.PostId,
                    AuthorId = save.Post.AuthorId,
                    AuthorDisplayName = save.Post.Author.DisplayName,
                    AuthorUserName = save.Post.Author.UserName ?? string.Empty,
                    Section = save.Post.Section.ToString(),
                    Type = save.Post.Type.ToString(),
                    CommunityId = save.Post.CommunityId,
                    CommunityNameAr = save.Post.Community != null ? save.Post.Community.NameAr : null,
                    CommunityNameEn = save.Post.Community != null ? save.Post.Community.NameEn : null,
                    BranchId = save.Post.BranchId,
                    BranchNameAr = save.Post.Branch != null ? save.Post.Branch.NameAr : null,
                    BranchNameEn = save.Post.Branch != null ? save.Post.Branch.NameEn : null,
                    Text = save.Post.Text,
                    Tags = save.Post.Tags
                        .OrderBy(tag => tag.Value)
                        .Select(tag => tag.Value)
                        .ToList(),
                    CommentCount = save.Post.Comments.Count(comment => comment.DeletedAtUtc == null),
                    LikeCount = save.Post.Likes.Count(),
                    SaveCount = save.Post.Saves.Count(),
                    PostCreatedAtUtc = save.Post.CreatedAtUtc,
                    PostUpdatedAtUtc = save.Post.UpdatedAtUtc
                })
                .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new PagedResponse<SavedPostResponse>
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

    public async Task<CommentLikeToggleResponse?> ToggleCommentLikeAsync(
        Guid userId,
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        var commentTarget = await _dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.Id == commentId
                && comment.DeletedAtUtc == null
                && comment.Post.DeletedAtUtc == null
                && comment.Post.ModeratedAtUtc == null
                && (comment.Post.CommunityId == null
                    || (comment.Post.Community!.IsActive
                        && (comment.Post.BranchId == null || comment.Post.Branch!.IsActive))))
            .Select(comment => new
            {
                comment.Id,
                comment.PostId,
                comment.AuthorId,
                comment.Text,
                PostSection = comment.Post.Section
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (commentTarget is null)
        {
            return null;
        }

        var isLiked = await ToggleRelationAsync(
            _dbContext.CommentLikes,
            like => like.CommentId == commentId && like.UserId == userId,
            () => new CommentLike
            {
                Id = Guid.NewGuid(),
                CommentId = commentId,
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            },
            () => NotificationStagingHelper.TryStagePostNotificationAsync(
                _dbContext,
                commentTarget.AuthorId,
                userId,
                NotificationType.CommentLike,
                commentTarget.PostSection,
                commentTarget.PostId,
                commentTarget.Id,
                commentTarget.Text,
                cancellationToken),
            cancellationToken);

        var likeCount = await _dbContext.CommentLikes
            .AsNoTracking()
            .CountAsync(like => like.CommentId == commentId, cancellationToken);

        return new CommentLikeToggleResponse
        {
            CommentId = commentId,
            IsLiked = isLiked,
            LikeCount = likeCount
        };
    }

    public async Task<BlockUserResult> BlockUserAsync(
        Guid blockerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (blockerId == targetUserId)
        {
            return new BlockUserResult(BlockUserStatus.SelfBlockNotAllowed, null);
        }

        var targetUser = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == targetUserId && user.IsActive && !user.IsDeleted)
            .Select(user => new
            {
                user.Id,
                UserName = user.UserName ?? string.Empty,
                user.DisplayName,
                user.AvatarMediaId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (targetUser is null)
        {
            return new BlockUserResult(BlockUserStatus.TargetUserNotFound, null);
        }

        var alreadyBlocked = await _dbContext.Blocks
            .AsNoTracking()
            .AnyAsync(
                block => block.BlockerId == blockerId
                    && block.BlockedUserId == targetUserId
                    && block.RemovedAtUtc == null,
                cancellationToken);

        if (alreadyBlocked)
        {
            return new BlockUserResult(BlockUserStatus.AlreadyBlocked, null);
        }

        var block = new Block
        {
            Id = Guid.NewGuid(),
            BlockerId = blockerId,
            BlockedUserId = targetUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Blocks.Add(block);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(block).State = EntityState.Detached;

            var duplicateExists = await _dbContext.Blocks
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.BlockerId == blockerId
                        && existing.BlockedUserId == targetUserId
                        && existing.RemovedAtUtc == null,
                    cancellationToken);

            if (duplicateExists)
            {
                return new BlockUserResult(BlockUserStatus.AlreadyBlocked, null);
            }

            throw;
        }

        return new BlockUserResult(
            BlockUserStatus.Succeeded,
            new BlockedUserResponse
            {
                BlockId = block.Id,
                UserId = targetUser.Id,
                UserName = targetUser.UserName,
                DisplayName = targetUser.DisplayName,
                AvatarMediaId = targetUser.AvatarMediaId,
                BlockedAtUtc = block.CreatedAtUtc
            });
    }

    public async Task<UnblockUserStatus> UnblockUserAsync(
        Guid blockerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (blockerId == targetUserId)
        {
            return UnblockUserStatus.SelfUnblockNotAllowed;
        }

        var block = await _dbContext.Blocks
            .FirstOrDefaultAsync(
                item => item.BlockerId == blockerId
                    && item.BlockedUserId == targetUserId
                    && item.RemovedAtUtc == null,
                cancellationToken);

        if (block is null)
        {
            return UnblockUserStatus.BlockNotFound;
        }

        block.RemovedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return UnblockUserStatus.Succeeded;
    }

    public async Task<IReadOnlyList<BlockedUserResponse>> GetBlockedUsersAsync(
        Guid blockerId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Blocks
            .AsNoTracking()
            .Where(block => block.BlockerId == blockerId
                && block.RemovedAtUtc == null
                && !block.BlockedUser.IsDeleted)
            .OrderByDescending(block => block.CreatedAtUtc)
            .ThenByDescending(block => block.Id)
            .Select(block => new BlockedUserResponse
            {
                BlockId = block.Id,
                UserId = block.BlockedUserId,
                UserName = block.BlockedUser.UserName ?? string.Empty,
                DisplayName = block.BlockedUser.DisplayName,
                AvatarMediaId = block.BlockedUser.AvatarMediaId,
                BlockedAtUtc = block.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    private Task<bool> IsPostVisibleAsync(Guid postId, CancellationToken cancellationToken)
    {
        return _dbContext.Posts
            .AsNoTracking()
            .Where(VisiblePostFilter)
            .AnyAsync(post => post.Id == postId, cancellationToken);
    }

    private async Task<bool> ToggleRelationAsync<TEntity>(
        DbSet<TEntity> dbSet,
        Expression<Func<TEntity, bool>> predicate,
        Func<TEntity> createEntity,
        Func<Task<Notification?>>? stageNotification,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var existing = await dbSet.FirstOrDefaultAsync(predicate, cancellationToken);

        if (existing is not null)
        {
            dbSet.Remove(existing);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return false;
            }
            catch (DbUpdateConcurrencyException)
            {
                _dbContext.Entry(existing).State = EntityState.Detached;
                return await dbSet.AsNoTracking().AnyAsync(predicate, cancellationToken);
            }
        }

        var entity = createEntity();
        dbSet.Add(entity);
        var stagedNotification = stageNotification is not null
            ? await stageNotification()
            : null;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(entity).State = EntityState.Detached;
            if (stagedNotification is not null)
            {
                _dbContext.Entry(stagedNotification).State = EntityState.Detached;
            }

            if (await dbSet.AsNoTracking().AnyAsync(predicate, cancellationToken))
            {
                return true;
            }

            if (stagedNotification is not null
                && stagedNotification.ActorId.HasValue
                && stagedNotification.PostId.HasValue
                && await NotificationStagingHelper.HasDuplicateNotificationAsync(
                    _dbContext,
                    stagedNotification.RecipientId,
                    stagedNotification.ActorId.Value,
                    stagedNotification.Type,
                    stagedNotification.PostId.Value,
                    stagedNotification.CommentId,
                    cancellationToken))
            {
                var retryEntity = createEntity();
                dbSet.Add(retryEntity);

                try
                {
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    return true;
                }
                catch (DbUpdateException)
                {
                    _dbContext.Entry(retryEntity).State = EntityState.Detached;

                    if (await dbSet.AsNoTracking().AnyAsync(predicate, cancellationToken))
                    {
                        return true;
                    }

                    throw;
                }
            }

            throw;
        }
    }
}
