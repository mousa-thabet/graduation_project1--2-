namespace graduation_project_backend.DTOs.Community;

public sealed class CommunityDetailResponse
{
    public Guid Id { get; init; }
    public string NameAr { get; init; } = string.Empty;
    public string NameEn { get; init; } = string.Empty;
    public string DescriptionAr { get; init; } = string.Empty;
    public string DescriptionEn { get; init; } = string.Empty;
    public string Color { get; init; } = string.Empty;
    public bool IsGeneral { get; init; }
    public int BranchCount { get; init; }
    public int MemberCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public IReadOnlyList<BranchResponse> Branches { get; init; } = [];
}
