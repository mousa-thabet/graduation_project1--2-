using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Course;
using graduation_project_backend.DTOs.Search;
using graduation_project_backend.Models.Content;

namespace graduation_project_backend.Services.Interfaces;

public interface ISearchService
{
    Task<GlobalSearchResponse> SearchAllAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<UserSearchResultResponse>> SearchUsersAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<PostResponse>> SearchPostsAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        CancellationToken cancellationToken = default);

    Task<CommunitySearchResponse> SearchCommunitiesAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CourseResponse>> SearchCoursesAsync(
        string query,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
