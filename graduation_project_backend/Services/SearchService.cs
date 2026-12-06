using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Course;
using graduation_project_backend.DTOs.Search;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class SearchService : ISearchService
{
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _dbContext;

    public SearchService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GlobalSearchResponse> SearchAllAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();

        var users = await SearchUsersAsync(term, currentUserId, page, pageSize, cancellationToken);
        var posts = await SearchPostsAsync(term, currentUserId, page, pageSize, null, null, cancellationToken);
        var communities = await SearchCommunitiesOnlyAsync(term, page, pageSize, cancellationToken);
        var branches = await SearchBranchesOnlyAsync(term, page, pageSize, cancellationToken);
        var courses = await SearchCoursesAsync(term, currentUserId, page, pageSize, cancellationToken);

        return new GlobalSearchResponse
        {
            Query = term,
            Users = users,
            Posts = posts,
            Communities = communities,
            Branches = branches,
            Courses = courses
        };
    }

    public Task<PagedResponse<UserSearchResultResponse>> SearchUsersAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();

        var dbQuery = _dbContext.Users
            .AsNoTracking()
            .Where(user => user.IsActive
                && !user.IsDeleted
                && (!currentUserId.HasValue
                    || !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == user.Id)
                            || (block.BlockerId == user.Id && block.BlockedUserId == currentUserId.Value))))
                && ((user.UserName != null && user.UserName.Contains(term))
                    || user.DisplayName.Contains(term)
                    || (user.StudyProfile != null && user.StudyProfile.University.Contains(term))
                    || (user.CommunityProfile != null
                        && (user.CommunityProfile.Headline.Contains(term)
                            || user.CommunityProfile.University.Contains(term)))))
            .OrderByDescending(user => user.UserName != null && user.UserName.StartsWith(term))
            .ThenByDescending(user => user.DisplayName.StartsWith(term))
            .ThenBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Select(user => new UserSearchResultResponse
            {
                UserId = user.Id,
                UserName = user.UserName ?? string.Empty,
                DisplayName = user.DisplayName,
                Headline = user.CommunityProfile != null && user.CommunityProfile.Headline.Length > 0
                    ? user.CommunityProfile.Headline
                    : null,
                AvatarMediaId = user.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == user.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? user.AvatarMediaId
                    : null,
                AvatarUrl = user.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == user.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? $"/api/media/{user.AvatarMediaId.Value}/content"
                    : null
            });

        return ExecutePagedQueryAsync(dbQuery, page, pageSize, defaultPageSize: 20, cancellationToken);
    }

    public Task<PagedResponse<PostResponse>> SearchPostsAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();

        IQueryable<Post> posts = _dbContext.Posts
            .AsNoTracking()
            .Where(post => post.DeletedAtUtc == null
                && post.ModeratedAtUtc == null
                && post.Author.IsActive
                && !post.Author.IsDeleted
                && (post.CommunityId == null
                    || (post.Community!.IsActive
                        && (post.BranchId == null || post.Branch!.IsActive)))
                && (!currentUserId.HasValue
                    || (!_dbContext.Blocks.Any(block =>
                            block.RemovedAtUtc == null
                            && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == post.AuthorId)
                                || (block.BlockerId == post.AuthorId && block.BlockedUserId == currentUserId.Value)))
                        && (post.Section == PostSection.Study
                            || post.AuthorId == currentUserId.Value
                            || (!post.Community!.IsGeneral
                                && _dbContext.CommunityMemberships.Any(membership =>
                                    membership.UserId == currentUserId.Value
                                    && membership.LeftAtUtc == null
                                    && membership.Community.IsGeneral
                                    && membership.Community.IsActive))
                            || (_dbContext.CommunityMemberships.Any(membership =>
                                    membership.UserId == currentUserId.Value
                                    && membership.CommunityId == post.CommunityId!.Value
                                    && membership.LeftAtUtc == null)
                                && (!post.BranchId.HasValue
                                    || _dbContext.BranchMemberships.Any(branchMembership =>
                                        branchMembership.UserId == currentUserId.Value
                                        && branchMembership.BranchId == post.BranchId.Value
                                        && branchMembership.LeftAtUtc == null))))))
                && (post.Text.Contains(term)
                    || (post.AchievementTask != null && post.AchievementTask.Contains(term))
                    || post.Tags.Any(tag => tag.Value.Contains(term))));

        if (section.HasValue)
        {
            posts = posts.Where(post => post.Section == section.Value);
        }

        if (type.HasValue)
        {
            posts = posts.Where(post => post.Type == type.Value);
        }

        var projected = posts
            .OrderByDescending(post => post.CreatedAtUtc)
            .ThenByDescending(post => post.Id)
            .Select(post => new PostResponse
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
            });

        return ExecutePagedQueryAsync(projected, page, pageSize, defaultPageSize: 20, cancellationToken);
    }

    public async Task<CommunitySearchResponse> SearchCommunitiesAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();

        var communities = await SearchCommunitiesOnlyAsync(term, page, pageSize, cancellationToken);
        var branches = await SearchBranchesOnlyAsync(term, page, pageSize, cancellationToken);

        return new CommunitySearchResponse
        {
            Communities = communities,
            Branches = branches
        };
    }

    public Task<PagedResponse<CourseResponse>> SearchCoursesAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();

        var dbQuery = _dbContext.Courses
            .AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published
                && course.DeletedAtUtc == null
                && course.Author.IsActive
                && !course.Author.IsDeleted
                && course.Community.IsActive
                && (course.BranchId == null || course.Branch!.IsActive)
                && (!currentUserId.HasValue
                    || !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == course.AuthorId)
                            || (block.BlockerId == course.AuthorId && block.BlockedUserId == currentUserId.Value))))
                && (course.Title.Contains(term)
                    || course.Description.Contains(term)
                    || course.Community.NameAr.Contains(term)
                    || course.Community.NameEn.Contains(term)
                    || (course.Branch != null
                        && (course.Branch.NameAr.Contains(term)
                            || course.Branch.NameEn.Contains(term)))))
            .OrderByDescending(course => course.PublishedAtUtc ?? course.CreatedAtUtc)
            .ThenByDescending(course => course.CreatedAtUtc)
            .ThenByDescending(course => course.Id)
            .Select(course => new CourseResponse
            {
                Id = course.Id,
                AuthorId = course.AuthorId,
                AuthorDisplayName = course.Author.DisplayName,
                AuthorUserName = course.Author.UserName ?? string.Empty,
                CommunityId = course.CommunityId,
                CommunityNameAr = course.Community.NameAr,
                CommunityNameEn = course.Community.NameEn,
                BranchId = course.BranchId,
                BranchNameAr = course.Branch != null ? course.Branch.NameAr : null,
                BranchNameEn = course.Branch != null ? course.Branch.NameEn : null,
                Level = course.Level.ToString(),
                Title = course.Title,
                Description = course.Description,
                Status = course.Status.ToString(),
                LessonCount = course.Lessons.Count(),
                TotalDurationMinutes = course.Lessons.Sum(lesson => (int?)lesson.DurationMinutes) ?? 0,
                EnrollmentCount = course.Enrollments.Count(enrollment => enrollment.LeftAtUtc == null),
                CreatedAtUtc = course.CreatedAtUtc,
                UpdatedAtUtc = course.UpdatedAtUtc,
                PublishedAtUtc = course.PublishedAtUtc
            });

        return ExecutePagedQueryAsync(dbQuery, page, pageSize, defaultPageSize: 20, cancellationToken);
    }

    private Task<PagedResponse<CommunityResponse>> SearchCommunitiesOnlyAsync(
        string term,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var dbQuery = _dbContext.Communities
            .AsNoTracking()
            .Where(community => community.IsActive
                && (community.NameAr.Contains(term)
                    || community.NameEn.Contains(term)
                    || community.DescriptionAr.Contains(term)
                    || community.DescriptionEn.Contains(term)))
            .OrderByDescending(community => community.IsGeneral)
            .ThenBy(community => community.NameEn)
            .ThenBy(community => community.Id)
            .Select(community => new CommunityResponse
            {
                Id = community.Id,
                NameAr = community.NameAr,
                NameEn = community.NameEn,
                DescriptionAr = community.DescriptionAr,
                DescriptionEn = community.DescriptionEn,
                Color = community.Color,
                IsGeneral = community.IsGeneral,
                BranchCount = community.Branches.Count(branch => branch.IsActive),
                MemberCount = community.Memberships.Count(membership => membership.LeftAtUtc == null),
                CreatedAtUtc = community.CreatedAtUtc,
                UpdatedAtUtc = community.UpdatedAtUtc
            });

        return ExecutePagedQueryAsync(dbQuery, page, pageSize, defaultPageSize: 20, cancellationToken);
    }

    private async Task<PagedResponse<BranchSearchItemResponse>> SearchBranchesOnlyAsync(
        string term,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var dbQuery = _dbContext.Branches
            .AsNoTracking()
            .Where(branch => branch.IsActive
                && branch.Community.IsActive
                && (branch.NameAr.Contains(term)
                    || branch.NameEn.Contains(term)
                    || branch.DescriptionAr.Contains(term)
                    || branch.DescriptionEn.Contains(term)
                    || branch.TagsJson.Contains(term)))
            .OrderBy(branch => branch.NameEn)
            .ThenBy(branch => branch.Id)
            .Select(branch => new
            {
                branch.Id,
                branch.CommunityId,
                CommunityNameAr = branch.Community.NameAr,
                CommunityNameEn = branch.Community.NameEn,
                branch.NameAr,
                branch.NameEn,
                branch.DescriptionAr,
                branch.DescriptionEn,
                branch.TagsJson,
                branch.IsSystemDefined,
                MemberCount = branch.Memberships.Count(membership => membership.LeftAtUtc == null),
                branch.CreatedAtUtc,
                branch.UpdatedAtUtc
            });

        var pagedRows = await ExecutePagedQueryAsync(dbQuery, page, pageSize, defaultPageSize: 20, cancellationToken);

        var items = pagedRows.Items
            .Select(row => new BranchSearchItemResponse
            {
                Id = row.Id,
                CommunityId = row.CommunityId,
                CommunityNameAr = row.CommunityNameAr,
                CommunityNameEn = row.CommunityNameEn,
                NameAr = row.NameAr,
                NameEn = row.NameEn,
                DescriptionAr = row.DescriptionAr,
                DescriptionEn = row.DescriptionEn,
                Tags = CommunityService.ParseTags(row.TagsJson),
                IsSystemDefined = row.IsSystemDefined,
                MemberCount = row.MemberCount,
                CreatedAtUtc = row.CreatedAtUtc,
                UpdatedAtUtc = row.UpdatedAtUtc
            })
            .ToList();

        return new PagedResponse<BranchSearchItemResponse>
        {
            Items = items,
            Page = pagedRows.Page,
            PageSize = pagedRows.PageSize,
            TotalCount = pagedRows.TotalCount,
            TotalPages = pagedRows.TotalPages,
            HasNextPage = pagedRows.HasNextPage,
            HasPreviousPage = pagedRows.HasPreviousPage
        };
    }

    private static async Task<PagedResponse<T>> ExecutePagedQueryAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        int defaultPageSize,
        CancellationToken cancellationToken)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? defaultPageSize : Math.Min(pageSize, MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new PagedResponse<T>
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
