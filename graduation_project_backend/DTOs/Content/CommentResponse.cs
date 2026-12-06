namespace graduation_project_backend.DTOs.Content;

public sealed class CommentResponse
{
    public Guid Id { get; init; }
    public Guid PostId { get; init; }
    public Guid AuthorId { get; init; }
    public string AuthorDisplayName { get; init; } = string.Empty;
    public string AuthorUserName { get; init; } = string.Empty;
    public Guid? ParentCommentId { get; init; }
    public string Text { get; init; } = string.Empty;
    public string? ReplyToHandle { get; init; }
    public int ReplyCount { get; init; }
    public int LikeCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
}
