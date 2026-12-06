using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Models.Social;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class FollowService : IFollowService
{
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _dbContext;

    public FollowService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FollowActionResult> FollowUserAsync(
        Guid followerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (followerId == targetUserId)
        {
            return new FollowActionResult(FollowActionStatus.SelfFollowNotAllowed, null);
        }

        if (!await CanInteractWithUserAsync(followerId, targetUserId, cancellationToken))
        {
            return new FollowActionResult(FollowActionStatus.TargetUserNotFound, null);
        }

        var existing = await QueryFollowedUserItemAsync(followerId, targetUserId, cancellationToken);
        if (existing is not null)
        {
            return new FollowActionResult(FollowActionStatus.AlreadyFollowing, existing);
        }

        var follow = new Follow
        {
            Id = Guid.NewGuid(),
            FollowerId = followerId,
            FollowedUserId = targetUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Follows.Add(follow);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(follow).State = EntityState.Detached;

            var concurrent = await QueryFollowedUserItemAsync(followerId, targetUserId, cancellationToken);
            if (concurrent is not null)
            {
                return new FollowActionResult(FollowActionStatus.AlreadyFollowing, concurrent);
            }

            throw;
        }

        var created = await QueryFollowedUserItemAsync(followerId, targetUserId, cancellationToken);
        return new FollowActionResult(FollowActionStatus.Created, created);
    }

    public async Task<UnfollowUserStatus> UnfollowUserAsync(
        Guid followerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (followerId == targetUserId)
        {
            return UnfollowUserStatus.SelfUnfollowNotAllowed;
        }

        if (!await CanInteractWithUserAsync(followerId, targetUserId, cancellationToken))
        {
            return UnfollowUserStatus.TargetUserNotFound;
        }

        var activeFollow = await _dbContext.Follows
            .FirstOrDefaultAsync(
                follow => follow.FollowerId == followerId
                    && follow.FollowedUserId == targetUserId
                    && follow.UnfollowedAtUtc == null,
                cancellationToken);

        if (activeFollow is null)
        {
            return UnfollowUserStatus.Succeeded;
        }

        activeFollow.UnfollowedAtUtc = DateTime.UtcNow;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.Entry(activeFollow).State = EntityState.Detached;
        }

        return UnfollowUserStatus.Succeeded;
    }

    public async Task<PagedResponse<FollowUserResponse>?> GetFollowersAsync(
        Guid targetUserId,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (!await CanViewTargetUserAsync(targetUserId, currentUserId, cancellationToken))
        {
            return null;
        }

        var query = VisibleFollowersQuery(targetUserId, currentUserId);
        return await ProjectAndPageFollowsAsync(
            query,
            follow => new FollowUserResponse
            {
                FollowId = follow.Id,
                UserId = follow.FollowerId,
                UserName = follow.Follower.UserName ?? string.Empty,
                DisplayName = follow.Follower.DisplayName,
                AvatarMediaId = follow.Follower.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.Follower.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? follow.Follower.AvatarMediaId
                    : null,
                AvatarUrl = follow.Follower.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.Follower.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? $"/api/media/{follow.Follower.AvatarMediaId.Value}/content"
                    : null,
                FollowedAtUtc = follow.CreatedAtUtc
            },
            page,
            pageSize,
            cancellationToken);
    }

    public async Task<PagedResponse<FollowUserResponse>?> GetFollowingAsync(
        Guid targetUserId,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (!await CanViewTargetUserAsync(targetUserId, currentUserId, cancellationToken))
        {
            return null;
        }

        return await ProjectFollowingAsync(targetUserId, currentUserId, page, pageSize, cancellationToken);
    }

    public Task<PagedResponse<FollowUserResponse>> GetMyFollowingAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return ProjectFollowingAsync(currentUserId, currentUserId, page, pageSize, cancellationToken);
    }

    public async Task<FollowStatusResponse?> GetFollowStatusAsync(
        Guid targetUserId,
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanViewTargetUserAsync(targetUserId, currentUserId, cancellationToken))
        {
            return null;
        }

        var followersCount = await VisibleFollowersQuery(targetUserId, currentUserId)
            .CountAsync(cancellationToken);

        var followingCount = await VisibleFollowingQuery(targetUserId, currentUserId)
            .CountAsync(cancellationToken);

        var isFollowing = currentUserId.HasValue
            && currentUserId.Value != targetUserId
            && await _dbContext.Follows
                .AsNoTracking()
                .AnyAsync(
                    follow => follow.FollowerId == currentUserId.Value
                        && follow.FollowedUserId == targetUserId
                        && follow.UnfollowedAtUtc == null,
                    cancellationToken);

        var isFollowedBy = currentUserId.HasValue
            && currentUserId.Value != targetUserId
            && await _dbContext.Follows
                .AsNoTracking()
                .AnyAsync(
                    follow => follow.FollowerId == targetUserId
                        && follow.FollowedUserId == currentUserId.Value
                        && follow.UnfollowedAtUtc == null,
                    cancellationToken);

        return new FollowStatusResponse
        {
            UserId = targetUserId,
            IsFollowing = isFollowing,
            IsFollowedBy = isFollowedBy,
            FollowersCount = followersCount,
            FollowingCount = followingCount
        };
    }

    private Task<PagedResponse<FollowUserResponse>> ProjectFollowingAsync(
        Guid targetUserId,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = VisibleFollowingQuery(targetUserId, currentUserId);
        return ProjectAndPageFollowsAsync(
            query,
            follow => new FollowUserResponse
            {
                FollowId = follow.Id,
                UserId = follow.FollowedUserId,
                UserName = follow.FollowedUser.UserName ?? string.Empty,
                DisplayName = follow.FollowedUser.DisplayName,
                AvatarMediaId = follow.FollowedUser.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.FollowedUser.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? follow.FollowedUser.AvatarMediaId
                    : null,
                AvatarUrl = follow.FollowedUser.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.FollowedUser.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? $"/api/media/{follow.FollowedUser.AvatarMediaId.Value}/content"
                    : null,
                FollowedAtUtc = follow.CreatedAtUtc
            },
            page,
            pageSize,
            cancellationToken);
    }

    private Task<FollowUserResponse?> QueryFollowedUserItemAsync(
        Guid followerId,
        Guid targetUserId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Follows
            .AsNoTracking()
            .Where(follow => follow.FollowerId == followerId
                && follow.FollowedUserId == targetUserId
                && follow.UnfollowedAtUtc == null)
            .Select(follow => new FollowUserResponse
            {
                FollowId = follow.Id,
                UserId = follow.FollowedUserId,
                UserName = follow.FollowedUser.UserName ?? string.Empty,
                DisplayName = follow.FollowedUser.DisplayName,
                AvatarMediaId = follow.FollowedUser.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.FollowedUser.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? follow.FollowedUser.AvatarMediaId
                    : null,
                AvatarUrl = follow.FollowedUser.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == follow.FollowedUser.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? $"/api/media/{follow.FollowedUser.AvatarMediaId.Value}/content"
                    : null,
                FollowedAtUtc = follow.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<bool> CanInteractWithUserAsync(
        Guid actorUserId,
        Guid targetUserId,
        CancellationToken cancellationToken)
    {
        var targetExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Id == targetUserId && user.IsActive && !user.IsDeleted, cancellationToken);

        if (!targetExists)
        {
            return false;
        }

        var hasActiveBlock = await _dbContext.Blocks
            .AsNoTracking()
            .AnyAsync(
                block => block.RemovedAtUtc == null
                    && ((block.BlockerId == actorUserId && block.BlockedUserId == targetUserId)
                        || (block.BlockerId == targetUserId && block.BlockedUserId == actorUserId)),
                cancellationToken);

        return !hasActiveBlock;
    }

    private Task<bool> CanViewTargetUserAsync(
        Guid targetUserId,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        if (currentUserId.HasValue && currentUserId.Value != targetUserId)
        {
            return CanInteractWithUserAsync(currentUserId.Value, targetUserId, cancellationToken);
        }

        return _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Id == targetUserId && user.IsActive && !user.IsDeleted, cancellationToken);
    }

    private IQueryable<Follow> VisibleFollowersQuery(Guid targetUserId, Guid? currentUserId)
    {
        return _dbContext.Follows
            .AsNoTracking()
            .Where(follow => follow.FollowedUserId == targetUserId
                && follow.UnfollowedAtUtc == null
                && follow.Follower.IsActive
                && !follow.Follower.IsDeleted
                && !_dbContext.Blocks.Any(block =>
                    block.RemovedAtUtc == null
                    && ((block.BlockerId == targetUserId && block.BlockedUserId == follow.FollowerId)
                        || (block.BlockerId == follow.FollowerId && block.BlockedUserId == targetUserId)))
                && (!currentUserId.HasValue
                    || !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == follow.FollowerId)
                            || (block.BlockerId == follow.FollowerId && block.BlockedUserId == currentUserId.Value)))));
    }

    private IQueryable<Follow> VisibleFollowingQuery(Guid targetUserId, Guid? currentUserId)
    {
        return _dbContext.Follows
            .AsNoTracking()
            .Where(follow => follow.FollowerId == targetUserId
                && follow.UnfollowedAtUtc == null
                && follow.FollowedUser.IsActive
                && !follow.FollowedUser.IsDeleted
                && !_dbContext.Blocks.Any(block =>
                    block.RemovedAtUtc == null
                    && ((block.BlockerId == targetUserId && block.BlockedUserId == follow.FollowedUserId)
                        || (block.BlockerId == follow.FollowedUserId && block.BlockedUserId == targetUserId)))
                && (!currentUserId.HasValue
                    || !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == follow.FollowedUserId)
                            || (block.BlockerId == follow.FollowedUserId && block.BlockedUserId == currentUserId.Value)))));
    }

    private static async Task<PagedResponse<FollowUserResponse>> ProjectAndPageFollowsAsync(
        IQueryable<Follow> query,
        Expression<Func<Follow, FollowUserResponse>> selector,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(follow => follow.CreatedAtUtc)
                .ThenByDescending(follow => follow.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(selector)
                .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new PagedResponse<FollowUserResponse>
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
}
