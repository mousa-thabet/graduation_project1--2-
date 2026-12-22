using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class PostService : IPostService
{
    private const int MaxPageSize = 50;
    private const int MaxTagsPerPost = 10;
    private const int MaxTagLength = 100;

    private readonly ApplicationDbContext _dbContext;
    private readonly IContentModerationService _contentModerationService;

    private static readonly Expression<Func<Post, bool>> VisiblePostFilter =
        post => post.DeletedAtUtc == null
            && post.ModeratedAtUtc == null
            && (post.CommunityId == null
                || (post.Community!.IsActive && (post.BranchId == null || post.Branch!.IsActive)));

    private static readonly Expression<Func<Post, PostResponse>> PostSelector =
        post => new PostResponse
        {
            Id = post.Id,
            AuthorId = post.AuthorId,
            AuthorDisplayName = post.Author.DisplayName,
            AuthorUserName = post.Author.UserName ?? string.Empty,
            Section = post.Section.ToString(),
            Type = post.Type.ToString(),
            CommunityId = post.CommunityId,
            CommunityNameAr = post.Community != null ? post.Community.NameAr : null,
            CommunityNameEn = post.Community != null ? post.Community.NameEn : null,
            BranchId = post.BranchId,
            BranchNameAr = post.Branch != null ? post.Branch.NameAr : null,
            BranchNameEn = post.Branch != null ? post.Branch.NameEn : null,
            Text = post.Text,
            Tags = post.Tags
                .OrderBy(tag => tag.Value)
                .Select(tag => tag.Value)
                .ToList(),
            Media = post.Media
                .OrderBy(media => media.SortOrder)
                .Select(media => new PostMediaSummaryResponse
                {
                    Id = media.Id,
                    MediaId = media.MediaId,
                    Type = media.Type.ToString(),
                    Name = media.Name,
                    SortOrder = media.SortOrder
                })
                .ToList(),
            AchievementMinutes = post.AchievementMinutes,
            AchievementTask = post.AchievementTask,
            AchievementStreak = post.AchievementStreak,
            LiveStatus = post.LiveStatus != null ? post.LiveStatus.Value.ToString() : null,
            LiveStartedAtUtc = post.LiveStartedAtUtc,
            LiveEndedAtUtc = post.LiveEndedAtUtc,
            LiveThumbnailMediaId = post.LiveThumbnailMediaId,
            LiveIsRecorded = post.LiveIsRecorded,
            CommentCount = post.Comments.Count(comment => comment.DeletedAtUtc == null),
            LikeCount = post.Likes.Count(),
            SaveCount = post.Saves.Count(),
            CreatedAtUtc = post.CreatedAtUtc,
            UpdatedAtUtc = post.UpdatedAtUtc
        };

    private static readonly Expression<Func<Comment, CommentResponse>> CommentSelector =
        comment => new CommentResponse
        {
            Id = comment.Id,
            PostId = comment.PostId,
            AuthorId = comment.AuthorId,
            AuthorDisplayName = comment.Author.DisplayName,
            AuthorUserName = comment.Author.UserName ?? string.Empty,
            ParentCommentId = comment.ParentCommentId,
            Text = comment.Text,
            ReplyToHandle = comment.ReplyToHandle,
            ReplyCount = comment.Replies.Count(reply => reply.DeletedAtUtc == null),
            LikeCount = comment.Likes.Count(),
            CreatedAtUtc = comment.CreatedAtUtc,
            UpdatedAtUtc = comment.UpdatedAtUtc
        };

    public PostService(
        ApplicationDbContext dbContext,
        IContentModerationService contentModerationService)
    {
        _dbContext = dbContext;
        _contentModerationService = contentModerationService;
    }

    public async Task<PagedResponse<PostResponse>> GetPostsAsync(
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        Guid? communityId = null,
        Guid? branchId = null,
        Guid? authorId = null,
        string? tag = null,
        string? search = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize);

        IQueryable<Post> query = ApplyVisiblePostAccessFilter(
            _dbContext.Posts.AsNoTracking(),
            currentUserId);

        if (section.HasValue)
        {
            query = query.Where(post => post.Section == section.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(post => post.Type == type.Value);
        }

        if (communityId.HasValue)
        {
            query = query.Where(post => post.CommunityId == communityId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(post => post.BranchId == branchId.Value);
        }

        if (authorId.HasValue)
        {
            query = query.Where(post => post.AuthorId == authorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            var normalizedTag = tag.Trim();
            query = query.Where(post => post.Tags.Any(item => item.Value == normalizedTag));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(post => post.Text.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(post => post.CreatedAtUtc)
                .ThenByDescending(post => post.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(PostSelector)
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public async Task<PagedResponse<PostResponse>> GetPersonalizedFeedAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        bool includeOwn = true,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize);

        IQueryable<Post> query = _dbContext.Posts
            .AsNoTracking()
            .Where(VisiblePostFilter)
            .Where(post => post.Author.IsActive
                && !post.Author.IsDeleted
                && !_dbContext.Blocks.Any(block =>
                    block.RemovedAtUtc == null
                    && ((block.BlockerId == currentUserId && block.BlockedUserId == post.AuthorId)
                        || (block.BlockerId == post.AuthorId && block.BlockedUserId == currentUserId)))
                && ((includeOwn && post.AuthorId == currentUserId)
                    || _dbContext.Follows.Any(follow =>
                        follow.FollowerId == currentUserId
                        && follow.FollowedUserId == post.AuthorId
                        && follow.UnfollowedAtUtc == null))
                && (post.Section == PostSection.Study
                    || post.AuthorId == currentUserId
                    || (!post.Community!.IsGeneral
                        && _dbContext.CommunityMemberships.Any(membership =>
                            membership.UserId == currentUserId
                            && membership.LeftAtUtc == null
                            && membership.Community.IsGeneral
                            && membership.Community.IsActive))
                    || (_dbContext.CommunityMemberships.Any(membership =>
                            membership.UserId == currentUserId
                            && membership.CommunityId == post.CommunityId!.Value
                            && membership.LeftAtUtc == null)
                        && (!post.BranchId.HasValue
                            || _dbContext.BranchMemberships.Any(branchMembership =>
                                branchMembership.UserId == currentUserId
                                && branchMembership.BranchId == post.BranchId.Value
                                && branchMembership.LeftAtUtc == null)))));

        if (section.HasValue)
        {
            query = query.Where(post => post.Section == section.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(post => post.Type == type.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(post => post.CreatedAtUtc)
                .ThenByDescending(post => post.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(PostSelector)
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public async Task<PagedResponse<PostResponse>?> GetCommunityPostsAsync(
        Guid communityId,
        int page,
        int pageSize,
        Guid? branchId = null,
        PostType? type = null,
        string? search = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (branchId.HasValue)
        {
            var branchExists = await _dbContext.Branches
                .AsNoTracking()
                .AnyAsync(
                    branch => branch.Id == branchId.Value
                        && branch.CommunityId == communityId
                        && branch.IsActive
                        && branch.Community.IsActive,
                    cancellationToken);

            if (!branchExists)
            {
                return null;
            }
        }
        else
        {
            var communityExists = await _dbContext.Communities
                .AsNoTracking()
                .AnyAsync(
                    community => community.Id == communityId && community.IsActive,
                    cancellationToken);

            if (!communityExists)
            {
                return null;
            }
        }

        return await GetPostsAsync(
            page,
            pageSize,
            PostSection.Community,
            type,
            communityId,
            branchId,
            authorId: null,
            tag: null,
            search: search,
            currentUserId: currentUserId,
            cancellationToken: cancellationToken);
    }

    public async Task<PostResponse?> GetPostByIdAsync(
        Guid postId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        return await ApplyVisiblePostAccessFilter(_dbContext.Posts.AsNoTracking(), currentUserId)
            .Where(post => post.Id == postId)
            .Select(PostSelector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PostMutationResult> CreatePostAsync(
        Guid userId,
        CreatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseEnumName<PostSection>(request.Section, out var section))
        {
            return new PostMutationResult(
                PostMutationStatus.InvalidInput,
                null,
                "Invalid post section. Allowed values: Study, Community.");
        }

        var typeInput = string.IsNullOrWhiteSpace(request.Type) ? "Post" : request.Type;
        if (!TryParseEnumName<PostType>(typeInput, out var type))
        {
            return new PostMutationResult(
                PostMutationStatus.InvalidInput,
                null,
                "Invalid post type. Allowed values: Post, Question, Live, Video.");
        }

        var trimmedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmedText) || trimmedText.Length > 280)
        {
            return new PostMutationResult(
                PostMutationStatus.InvalidInput,
                null,
                "Post text must be between 1 and 280 characters.");
        }

        if (!TryNormalizeTags(request.Tags, out var normalizedTags, out var tagError))
        {
            return new PostMutationResult(PostMutationStatus.InvalidInput, null, tagError);
        }

        var attachedMedia = new List<(MediaFile MediaFile, MediaType Type)>();
        if (request.MediaIds is { Count: > 0 })
        {
            if (request.MediaIds.Any(id => id == Guid.Empty))
            {
                return new PostMutationResult(
                    PostMutationStatus.InvalidInput,
                    null,
                    "Invalid media ID.");
            }

            var uniqueMediaIds = request.MediaIds.Distinct().ToList();
            var mediaFiles = await _dbContext.MediaFiles
                .AsNoTracking()
                .Where(item => uniqueMediaIds.Contains(item.Id) && item.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);

            var mediaById = mediaFiles.ToDictionary(item => item.Id);
            foreach (var mediaId in uniqueMediaIds)
            {
                if (!mediaById.TryGetValue(mediaId, out var mediaFile))
                {
                    return new PostMutationResult(
                        PostMutationStatus.InvalidInput,
                        null,
                        "One or more attached media files were not found or have been deleted.");
                }

                if (!mediaFile.OwnerUserId.HasValue || mediaFile.OwnerUserId.Value != userId)
                {
                    return new PostMutationResult(
                        PostMutationStatus.Forbidden,
                        null,
                        "You can only attach your own media files to a post.");
                }

                if (mediaFile.Purpose != MediaPurpose.PostAttachment)
                {
                    return new PostMutationResult(
                        PostMutationStatus.InvalidInput,
                        null,
                        "Attached media files must be uploaded with purpose 'PostAttachment'.");
                }

                if (!TryResolvePostMediaType(mediaFile.ContentType, out var mediaType))
                {
                    return new PostMutationResult(
                        PostMutationStatus.InvalidInput,
                        null,
                        "Attached media file type is not supported for posts.");
                }

                attachedMedia.Add((mediaFile, mediaType));
            }
        }

        if (section == PostSection.Study)
        {
            if (request.CommunityId.HasValue || request.BranchId.HasValue)
            {
                return new PostMutationResult(
                    PostMutationStatus.InvalidInput,
                    null,
                    "Study posts cannot specify a community or branch.");
            }
        }
        else
        {
            if (!request.CommunityId.HasValue || request.CommunityId.Value == Guid.Empty)
            {
                return new PostMutationResult(
                    PostMutationStatus.InvalidInput,
                    null,
                    "CommunityId is required for Community posts.");
            }

            var communityExists = await _dbContext.Communities
                .AsNoTracking()
                .AnyAsync(
                    community => community.Id == request.CommunityId.Value && community.IsActive,
                    cancellationToken);

            if (!communityExists)
            {
                return new PostMutationResult(
                    PostMutationStatus.CommunityNotFound,
                    null,
                    "Community not found.");
            }

            if (request.BranchId.HasValue)
            {
                if (request.BranchId.Value == Guid.Empty)
                {
                    return new PostMutationResult(
                        PostMutationStatus.InvalidInput,
                        null,
                        "Invalid branch ID.");
                }

                var branchExists = await _dbContext.Branches
                    .AsNoTracking()
                    .AnyAsync(
                        branch => branch.Id == request.BranchId.Value
                            && branch.CommunityId == request.CommunityId.Value
                            && branch.IsActive,
                        cancellationToken);

                if (!branchExists)
                {
                    return new PostMutationResult(
                        PostMutationStatus.BranchNotFound,
                        null,
                        "Branch not found in the specified community.");
                }
            }
        }

        var nowUtc = DateTime.UtcNow;
        var post = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = userId,
            Section = section,
            Type = type,
            CommunityId = section == PostSection.Community ? request.CommunityId : null,
            BranchId = section == PostSection.Community ? request.BranchId : null,
            Text = trimmedText,
            CreatedAtUtc = nowUtc,
            AchievementMinutes = request.AchievementMinutes,
            AchievementTask = string.IsNullOrWhiteSpace(request.AchievementTask)
                ? null
                : request.AchievementTask.Trim(),
            AchievementStreak = request.AchievementStreak,
            LiveStatus = type == PostType.Live ? LiveStatus.Live : null,
            LiveStartedAtUtc = type == PostType.Live ? nowUtc : null
        };

        foreach (var tagValue in normalizedTags)
        {
            post.Tags.Add(new PostTag
            {
                Id = Guid.NewGuid(),
                PostId = post.Id,
                Value = tagValue
            });
        }

        for (var i = 0; i < attachedMedia.Count; i++)
        {
            var (mediaFile, mediaType) = attachedMedia[i];
            post.Media.Add(new PostMedia
            {
                Id = Guid.NewGuid(),
                PostId = post.Id,
                MediaId = mediaFile.Id,
                Type = mediaType,
                Name = mediaFile.OriginalFileName,
                SortOrder = i
            });
        }

        _dbContext.Posts.Add(post);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetPostByIdAsync(post.Id, userId, cancellationToken);
        return new PostMutationResult(PostMutationStatus.Succeeded, created);
    }

    public async Task<PostMutationResult> UpdatePostAsync(
        Guid userId,
        Guid postId,
        UpdatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        var post = await _dbContext.Posts
            .Include(item => item.Tags)
            .FirstOrDefaultAsync(item => item.Id == postId && item.DeletedAtUtc == null, cancellationToken);

        if (post is null)
        {
            return new PostMutationResult(PostMutationStatus.NotFound, null, "Post not found.");
        }

        if (post.AuthorId != userId)
        {
            return new PostMutationResult(
                PostMutationStatus.Forbidden,
                null,
                "You can only edit your own posts.");
        }

        if (post.ModeratedAtUtc.HasValue)
        {
            return new PostMutationResult(
                PostMutationStatus.Forbidden,
                null,
                "Moderated posts cannot be edited.");
        }

        var trimmedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmedText) || trimmedText.Length > 280)
        {
            return new PostMutationResult(
                PostMutationStatus.InvalidInput,
                null,
                "Post text must be between 1 and 280 characters.");
        }

        if (!TryNormalizeTags(request.Tags, out var normalizedTags, out var tagError))
        {
            return new PostMutationResult(PostMutationStatus.InvalidInput, null, tagError);
        }

        post.Text = trimmedText;
        post.UpdatedAtUtc = DateTime.UtcNow;

        if (request.AchievementMinutes.HasValue)
        {
            post.AchievementMinutes = request.AchievementMinutes;
        }

        if (request.AchievementTask is not null)
        {
            post.AchievementTask = string.IsNullOrWhiteSpace(request.AchievementTask)
                ? null
                : request.AchievementTask.Trim();
        }

        if (request.AchievementStreak.HasValue)
        {
            post.AchievementStreak = request.AchievementStreak;
        }

        if (request.Tags is not null)
        {
            var desiredSet = new HashSet<string>(normalizedTags, StringComparer.OrdinalIgnoreCase);
            var existingToRemove = post.Tags
                .Where(existing => !desiredSet.Contains(existing.Value))
                .ToList();

            if (existingToRemove.Count > 0)
            {
                _dbContext.PostTags.RemoveRange(existingToRemove);
            }

            var existingValues = new HashSet<string>(
                post.Tags.Except(existingToRemove).Select(existing => existing.Value),
                StringComparer.OrdinalIgnoreCase);

            foreach (var tagValue in normalizedTags)
            {
                if (!existingValues.Contains(tagValue))
                {
                    _dbContext.PostTags.Add(new PostTag
                    {
                        Id = Guid.NewGuid(),
                        PostId = post.Id,
                        Value = tagValue
                    });
                }
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetPostByIdAsync(post.Id, userId, cancellationToken);
        return new PostMutationResult(PostMutationStatus.Succeeded, updated);
    }

    public async Task<ContentDeleteStatus> DeletePostAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default)
    {
        var post = await _dbContext.Posts
            .FirstOrDefaultAsync(item => item.Id == postId && item.DeletedAtUtc == null, cancellationToken);

        if (post is null)
        {
            return ContentDeleteStatus.NotFound;
        }

        if (post.AuthorId != userId)
        {
            return ContentDeleteStatus.Forbidden;
        }

        var nowUtc = DateTime.UtcNow;
        post.DeletedAtUtc = nowUtc;
        post.UpdatedAtUtc = nowUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ContentDeleteStatus.Succeeded;
    }

    public async Task<PagedResponse<CommentResponse>?> GetCommentsAsync(
        Guid postId,
        int page,
        int pageSize,
        Guid? parentCommentId = null,
        CancellationToken cancellationToken = default)
    {
        var postVisible = await _dbContext.Posts
            .AsNoTracking()
            .Where(VisiblePostFilter)
            .AnyAsync(post => post.Id == postId, cancellationToken);

        if (!postVisible)
        {
            return null;
        }

        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize);

        var query = _dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.PostId == postId && comment.DeletedAtUtc == null);

        if (parentCommentId.HasValue)
        {
            query = query.Where(comment => comment.ParentCommentId == parentCommentId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderBy(comment => comment.CreatedAtUtc)
                .ThenBy(comment => comment.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(CommentSelector)
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public async Task<CommentMutationResult> AddCommentAsync(
        Guid userId,
        Guid postId,
        CreateCommentRequest request,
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
                post.Section
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (postTarget is null)
        {
            return new CommentMutationResult(CommentMutationStatus.NotFound, null, "Post not found.");
        }

        var trimmedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmedText) || trimmedText.Length > 200)
        {
            return new CommentMutationResult(
                CommentMutationStatus.InvalidInput,
                null,
                "Comment text must be between 1 and 200 characters.");
        }

        Guid? parentCommentAuthorId = null;
        if (request.ParentCommentId.HasValue)
        {
            if (request.ParentCommentId.Value == Guid.Empty)
            {
                return new CommentMutationResult(
                    CommentMutationStatus.InvalidInput,
                    null,
                    "Invalid parent comment ID.");
            }

            var parentComment = await _dbContext.Comments
                .AsNoTracking()
                .Where(parent => parent.Id == request.ParentCommentId.Value
                    && parent.PostId == postId
                    && parent.DeletedAtUtc == null)
                .Select(parent => new
                {
                    parent.Id,
                    parent.AuthorId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (parentComment is null)
            {
                return new CommentMutationResult(
                    CommentMutationStatus.ParentCommentNotFound,
                    null,
                    "Parent comment was not found in this post.");
            }

            parentCommentAuthorId = parentComment.AuthorId;
        }

        var moderationCheck = await CheckCommentModerationAsync(trimmedText, cancellationToken);
        if (moderationCheck is not null)
        {
            return moderationCheck;
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorId = userId,
            ParentCommentId = request.ParentCommentId,
            Text = trimmedText,
            ReplyToHandle = string.IsNullOrWhiteSpace(request.ReplyToHandle)
                ? null
                : request.ReplyToHandle.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Comments.Add(comment);

        var notificationRecipientId = parentCommentAuthorId ?? postTarget.AuthorId;
        var notificationType = parentCommentAuthorId.HasValue
            ? NotificationType.CommentReply
            : NotificationType.PostComment;

        await NotificationStagingHelper.TryStagePostNotificationAsync(
            _dbContext,
            notificationRecipientId,
            userId,
            notificationType,
            postTarget.Section,
            postTarget.Id,
            comment.Id,
            comment.Text,
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await _dbContext.Comments
            .AsNoTracking()
            .Where(item => item.Id == comment.Id)
            .Select(CommentSelector)
            .FirstOrDefaultAsync(cancellationToken);

        return new CommentMutationResult(CommentMutationStatus.Succeeded, created);
    }

    public async Task<CommentMutationResult> UpdateCommentAsync(
        Guid userId,
        Guid commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var comment = await _dbContext.Comments
            .FirstOrDefaultAsync(
                item => item.Id == commentId
                    && item.DeletedAtUtc == null
                    && item.Post.DeletedAtUtc == null
                    && item.Post.ModeratedAtUtc == null,
                cancellationToken);

        if (comment is null)
        {
            return new CommentMutationResult(CommentMutationStatus.NotFound, null, "Comment not found.");
        }

        if (comment.AuthorId != userId)
        {
            return new CommentMutationResult(
                CommentMutationStatus.Forbidden,
                null,
                "You can only edit your own comments.");
        }

        var trimmedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmedText) || trimmedText.Length > 200)
        {
            return new CommentMutationResult(
                CommentMutationStatus.InvalidInput,
                null,
                "Comment text must be between 1 and 200 characters.");
        }

        var moderationCheck = await CheckCommentModerationAsync(trimmedText, cancellationToken);
        if (moderationCheck is not null)
        {
            return moderationCheck;
        }

        comment.Text = trimmedText;
        comment.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await _dbContext.Comments
            .AsNoTracking()
            .Where(item => item.Id == comment.Id)
            .Select(CommentSelector)
            .FirstOrDefaultAsync(cancellationToken);

        return new CommentMutationResult(CommentMutationStatus.Succeeded, updated);
    }

    public async Task<ContentDeleteStatus> DeleteCommentAsync(
        Guid userId,
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        var comment = await _dbContext.Comments
            .FirstOrDefaultAsync(item => item.Id == commentId && item.DeletedAtUtc == null, cancellationToken);

        if (comment is null)
        {
            return ContentDeleteStatus.NotFound;
        }

        if (comment.AuthorId != userId)
        {
            return ContentDeleteStatus.Forbidden;
        }

        var nowUtc = DateTime.UtcNow;
        comment.DeletedAtUtc = nowUtc;
        comment.UpdatedAtUtc = nowUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ContentDeleteStatus.Succeeded;
    }

    private async Task<CommentMutationResult?> CheckCommentModerationAsync(
        string text,
        CancellationToken cancellationToken)
    {
        var moderationResult = await _contentModerationService.ModerateAsync(text, cancellationToken);
        return moderationResult.Decision switch
        {
            ModerationDecision.Allowed => null,
            ModerationDecision.Flagged => new CommentMutationResult(
                CommentMutationStatus.ContentRejected,
                null,
                "This comment was rejected because it contains offensive or inappropriate content."),
            ModerationDecision.Unavailable => new CommentMutationResult(
                CommentMutationStatus.ModerationUnavailable,
                null,
                "Unable to verify your comment right now. Please try again later."),
            _ => new CommentMutationResult(
                CommentMutationStatus.ModerationUnavailable,
                null,
                "Unable to verify your comment right now. Please try again later.")
        };
    }

    private IQueryable<Post> ApplyVisiblePostAccessFilter(
        IQueryable<Post> query,
        Guid? currentUserId)
    {
        query = query.Where(VisiblePostFilter);

        if (!currentUserId.HasValue)
        {
            return query;
        }

        var viewerId = currentUserId.Value;
        return query.Where(post =>
            post.AuthorId == viewerId
            || !_dbContext.Blocks.Any(block =>
                block.RemovedAtUtc == null
                && ((block.BlockerId == viewerId && block.BlockedUserId == post.AuthorId)
                    || (block.BlockerId == post.AuthorId && block.BlockedUserId == viewerId))));
    }

    private static (int Page, int PageSize) NormalizePagination(int page, int pageSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);
        return (normalizedPage, normalizedPageSize);
    }

    private static PagedResponse<T> CreatePagedResponse<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResponse<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1 && totalPages > 0
        };
    }

    private static bool TryParseEnumName<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value) || int.TryParse(value, out _))
        {
            parsed = default;
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out parsed) && Enum.IsDefined(parsed);
    }

    private static bool TryResolvePostMediaType(string? contentType, out MediaType mediaType)
    {
        var normalized = contentType?.Split(';')[0].Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.StartsWith("image/", StringComparison.Ordinal))
        {
            mediaType = MediaType.Image;
            return true;
        }

        if (normalized.StartsWith("video/", StringComparison.Ordinal))
        {
            mediaType = MediaType.Video;
            return true;
        }

        if (normalized.StartsWith("audio/", StringComparison.Ordinal))
        {
            mediaType = MediaType.Audio;
            return true;
        }

        mediaType = default;
        return false;
    }

    private static bool TryNormalizeTags(
        IReadOnlyList<string>? rawTags,
        out IReadOnlyList<string> normalizedTags,
        out string? errorMessage)
    {
        if (rawTags is null || rawTags.Count == 0)
        {
            normalizedTags = [];
            errorMessage = null;
            return true;
        }

        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawTag in rawTags)
        {
            if (string.IsNullOrWhiteSpace(rawTag))
            {
                continue;
            }

            var trimmed = rawTag.Trim();
            if (trimmed.Length > MaxTagLength)
            {
                normalizedTags = [];
                errorMessage = $"Each tag must be {MaxTagLength} characters or fewer.";
                return false;
            }

            if (seen.Add(trimmed))
            {
                result.Add(trimmed);
                if (result.Count > MaxTagsPerPost)
                {
                    normalizedTags = [];
                    errorMessage = $"A post can have at most {MaxTagsPerPost} tags.";
                    return false;
                }
            }
        }

        normalizedTags = result;
        errorMessage = null;
        return true;
    }
}
