namespace graduation_project_backend.DTOs.Social;

public sealed class FollowUserResponse
{
    public Guid FollowId { get; init; }
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public string? AvatarUrl { get; init; }
    public DateTime FollowedAtUtc { get; init; }
}
