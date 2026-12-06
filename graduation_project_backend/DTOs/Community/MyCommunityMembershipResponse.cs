namespace graduation_project_backend.DTOs.Community;

public sealed class MyCommunityMembershipResponse
{
    public Guid MembershipId { get; init; }
    public Guid CommunityId { get; init; }
    public string NameAr { get; init; } = string.Empty;
    public string NameEn { get; init; } = string.Empty;
    public string DescriptionAr { get; init; } = string.Empty;
    public string DescriptionEn { get; init; } = string.Empty;
    public string Color { get; init; } = string.Empty;
    public bool IsGeneral { get; init; }
    public int JoinedBranchCount { get; init; }
    public DateTime JoinedAtUtc { get; init; }
}
