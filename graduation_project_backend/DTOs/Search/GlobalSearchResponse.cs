using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Course;

namespace graduation_project_backend.DTOs.Search;

public sealed class GlobalSearchResponse
{
    public string Query { get; init; } = string.Empty;
    public PagedResponse<UserSearchResultResponse> Users { get; init; } = null!;
    public PagedResponse<PostResponse> Posts { get; init; } = null!;
    public PagedResponse<CommunityResponse> Communities { get; init; } = null!;
    public PagedResponse<BranchSearchItemResponse> Branches { get; init; } = null!;
    public PagedResponse<CourseResponse> Courses { get; init; } = null!;
}
