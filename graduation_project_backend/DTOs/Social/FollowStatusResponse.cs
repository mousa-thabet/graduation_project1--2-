namespace graduation_project_backend.DTOs.Social;

public sealed class FollowStatusResponse
{
    public Guid UserId { get; init; }
    public bool IsFollowing { get; init; }
    public bool IsFollowedBy { get; init; }
    public int FollowersCount { get; init; }
    public int FollowingCount { get; init; }
}
