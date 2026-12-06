namespace graduation_project_backend.DTOs.Community;

public sealed class MembershipMemberResponse
{
    public Guid MembershipId { get; init; }
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public DateTime JoinedAtUtc { get; init; }
}
