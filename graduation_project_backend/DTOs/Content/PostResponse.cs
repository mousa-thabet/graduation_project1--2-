namespace graduation_project_backend.DTOs.Content;

public sealed class PostResponse
{
    public Guid Id { get; init; }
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
    public IReadOnlyList<PostMediaSummaryResponse> Media { get; init; } = [];
    public int? AchievementMinutes { get; init; }
    public string? AchievementTask { get; init; }
    public int? AchievementStreak { get; init; }
    public string? LiveStatus { get; init; }
    public DateTime? LiveStartedAtUtc { get; init; }
    public DateTime? LiveEndedAtUtc { get; init; }
    public Guid? LiveThumbnailMediaId { get; init; }
    public bool? LiveIsRecorded { get; init; }
    public int CommentCount { get; init; }
    public int LikeCount { get; init; }
    public int SaveCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
}
