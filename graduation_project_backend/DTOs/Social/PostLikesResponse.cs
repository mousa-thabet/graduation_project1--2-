namespace graduation_project_backend.DTOs.Social;

public sealed class PostLikeUserResponse
{
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public DateTime LikedAtUtc { get; init; }
}

public sealed class PostLikesResponse
{
    public Guid PostId { get; init; }
    public int LikeCount { get; init; }
    public IReadOnlyList<PostLikeUserResponse> Users { get; init; } = [];
}
