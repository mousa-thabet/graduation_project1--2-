using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;

namespace graduation_project_backend.DTOs.Search;

public sealed class CommunitySearchResponse
{
    public PagedResponse<CommunityResponse> Communities { get; init; } = null!;
    public PagedResponse<BranchSearchItemResponse> Branches { get; init; } = null!;
}
