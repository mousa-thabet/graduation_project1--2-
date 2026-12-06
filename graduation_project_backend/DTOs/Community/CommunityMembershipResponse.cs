namespace graduation_project_backend.DTOs.Community;

public sealed class CommunityMembershipResponse
{
    public Guid MembershipId { get; init; }
    public Guid CommunityId { get; init; }
    public string CommunityNameAr { get; init; } = string.Empty;
    public string CommunityNameEn { get; init; } = string.Empty;
    public DateTime JoinedAtUtc { get; init; }
}
