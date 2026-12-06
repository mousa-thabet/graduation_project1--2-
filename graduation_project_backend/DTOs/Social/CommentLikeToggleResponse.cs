namespace graduation_project_backend.DTOs.Social;

public sealed class CommentLikeToggleResponse
{
    public Guid CommentId { get; init; }
    public bool IsLiked { get; init; }
    public int LikeCount { get; init; }
}
