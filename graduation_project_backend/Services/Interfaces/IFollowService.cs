using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;

namespace graduation_project_backend.Services.Interfaces;

public interface IFollowService
{
    Task<FollowActionResult> FollowUserAsync(
        Guid followerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<UnfollowUserStatus> UnfollowUserAsync(
        Guid followerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<FollowUserResponse>?> GetFollowersAsync(
        Guid targetUserId,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<FollowUserResponse>?> GetFollowingAsync(
        Guid targetUserId,
        Guid? currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<FollowUserResponse>> GetMyFollowingAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<FollowStatusResponse?> GetFollowStatusAsync(
        Guid targetUserId,
        Guid? currentUserId,
        CancellationToken cancellationToken = default);
}

public enum FollowActionStatus
{
    Created,
    AlreadyFollowing,
    SelfFollowNotAllowed,
    TargetUserNotFound
}

public sealed record FollowActionResult(
    FollowActionStatus Status,
    FollowUserResponse? Follow);

public enum UnfollowUserStatus
{
    Succeeded,
    SelfUnfollowNotAllowed,
    TargetUserNotFound
}
