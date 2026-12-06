using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Social;

namespace graduation_project_backend.Services.Interfaces;

public interface ISocialService
{
    Task<PostLikeToggleResponse?> TogglePostLikeAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default);

    Task<PostLikesResponse?> GetPostLikesAsync(
        Guid postId,
        CancellationToken cancellationToken = default);

    Task<PostSaveToggleResponse?> TogglePostSaveAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<SavedPostResponse>> GetSavedPostsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CommentLikeToggleResponse?> ToggleCommentLikeAsync(
        Guid userId,
        Guid commentId,
        CancellationToken cancellationToken = default);

    Task<BlockUserResult> BlockUserAsync(
        Guid blockerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<UnblockUserStatus> UnblockUserAsync(
        Guid blockerId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BlockedUserResponse>> GetBlockedUsersAsync(
        Guid blockerId,
        CancellationToken cancellationToken = default);
}

public enum BlockUserStatus
{
    Succeeded,
    SelfBlockNotAllowed,
    TargetUserNotFound,
    AlreadyBlocked
}

public sealed record BlockUserResult(
    BlockUserStatus Status,
    BlockedUserResponse? Block);

public enum UnblockUserStatus
{
    Succeeded,
    SelfUnblockNotAllowed,
    BlockNotFound
}
