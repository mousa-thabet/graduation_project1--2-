namespace graduation_project_backend.DTOs.Social;

public sealed class BlockedUserResponse
{
    public Guid BlockId { get; init; }
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public DateTime BlockedAtUtc { get; init; }
}
