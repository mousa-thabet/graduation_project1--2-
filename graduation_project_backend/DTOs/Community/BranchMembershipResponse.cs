namespace graduation_project_backend.DTOs.Community;

public sealed class BranchMembershipResponse
{
    public Guid MembershipId { get; init; }
    public Guid BranchId { get; init; }
    public Guid CommunityId { get; init; }
    public string BranchNameAr { get; init; } = string.Empty;
    public string BranchNameEn { get; init; } = string.Empty;
    public string CommunityNameAr { get; init; } = string.Empty;
    public string CommunityNameEn { get; init; } = string.Empty;
    public DateTime JoinedAtUtc { get; init; }
    public bool AutoJoinedCommunity { get; init; }
}
