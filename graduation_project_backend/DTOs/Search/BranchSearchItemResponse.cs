namespace graduation_project_backend.DTOs.Search;

public sealed class BranchSearchItemResponse
{
    public Guid Id { get; init; }
    public Guid CommunityId { get; init; }
    public string CommunityNameAr { get; init; } = string.Empty;
    public string CommunityNameEn { get; init; } = string.Empty;
    public string NameAr { get; init; } = string.Empty;
    public string NameEn { get; init; } = string.Empty;
    public string DescriptionAr { get; init; } = string.Empty;
    public string DescriptionEn { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
    public bool IsSystemDefined { get; init; }
    public int MemberCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
}
