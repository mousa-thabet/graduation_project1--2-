using graduation_project_backend.DTOs.Community;

namespace graduation_project_backend.Services.Interfaces;

public interface ICommunityService
{
    Task<IReadOnlyList<CommunityResponse>> GetCommunitiesAsync(
        CancellationToken cancellationToken = default);

    Task<CommunityDetailResponse?> GetCommunityByIdAsync(
        Guid communityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BranchResponse>?> GetBranchesByCommunityIdAsync(
        Guid communityId,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> GetBranchByIdAsync(
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> GetBranchByIdAsync(
        Guid communityId,
        Guid branchId,
        CancellationToken cancellationToken = default);
}
