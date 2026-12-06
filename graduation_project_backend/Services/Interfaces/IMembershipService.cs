using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;

namespace graduation_project_backend.Services.Interfaces;

public interface IMembershipService
{
    Task<CommunityJoinResult> JoinCommunityAsync(
        Guid userId,
        Guid communityId,
        CancellationToken cancellationToken = default);

    Task<MembershipLeaveStatus> LeaveCommunityAsync(
        Guid userId,
        Guid communityId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<MembershipMemberResponse>?> GetCommunityMembersAsync(
        Guid communityId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyCommunityMembershipResponse>> GetMyCommunityMembershipsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<BranchJoinResult> JoinBranchAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<MembershipLeaveStatus> LeaveBranchAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<MembershipMemberResponse>?> GetBranchMembersAsync(
        Guid branchId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyBranchMembershipResponse>> GetMyBranchMembershipsAsync(
        Guid userId,
        Guid? communityId = null,
        CancellationToken cancellationToken = default);
}

public enum MembershipJoinStatus
{
    Succeeded,
    TargetNotFound,
    AlreadyMember
}

public sealed record CommunityJoinResult(
    MembershipJoinStatus Status,
    CommunityMembershipResponse? Membership);

public sealed record BranchJoinResult(
    MembershipJoinStatus Status,
    BranchMembershipResponse? Membership);

public enum MembershipLeaveStatus
{
    Succeeded,
    NotMember
}
