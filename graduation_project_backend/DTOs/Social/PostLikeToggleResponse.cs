namespace graduation_project_backend.DTOs.Social;

public sealed class PostLikeToggleResponse
{
    public Guid PostId { get; init; }
    public bool IsLiked { get; init; }
    public int LikeCount { get; init; }
}
