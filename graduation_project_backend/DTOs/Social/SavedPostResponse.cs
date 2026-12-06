namespace graduation_project_backend.DTOs.Social;

public sealed class SavedPostResponse
{
    public Guid SaveId { get; init; }
    public DateTime SavedAtUtc { get; init; }
    public Guid PostId { get; init; }
    public Guid AuthorId { get; init; }
    public string AuthorDisplayName { get; init; } = string.Empty;
    public string AuthorUserName { get; init; } = string.Empty;
    public string Section { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public Guid? CommunityId { get; init; }
    public string? CommunityNameAr { get; init; }
    public string? CommunityNameEn { get; init; }
    public Guid? BranchId { get; init; }
    public string? BranchNameAr { get; init; }
    public string? BranchNameEn { get; init; }
    public string Text { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
    public int CommentCount { get; init; }
    public int LikeCount { get; init; }
    public int SaveCount { get; init; }
    public DateTime PostCreatedAtUtc { get; init; }
    public DateTime? PostUpdatedAtUtc { get; init; }
}
