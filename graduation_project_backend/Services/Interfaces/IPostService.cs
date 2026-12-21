using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;

namespace graduation_project_backend.Services.Interfaces;

public interface IPostService
{
    Task<PagedResponse<PostResponse>> GetPostsAsync(
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        Guid? communityId = null,
        Guid? branchId = null,
        Guid? authorId = null,
        string? tag = null,
        string? search = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<PostResponse>> GetPersonalizedFeedAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        PostSection? section = null,
        PostType? type = null,
        bool includeOwn = true,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<PostResponse>?> GetCommunityPostsAsync(
        Guid communityId,
        int page,
        int pageSize,
        Guid? branchId = null,
        PostType? type = null,
        string? search = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<PostResponse?> GetPostByIdAsync(
        Guid postId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<PostMutationResult> CreatePostAsync(
        Guid userId,
        CreatePostRequest request,
        CancellationToken cancellationToken = default);

    Task<PostMutationResult> UpdatePostAsync(
        Guid userId,
        Guid postId,
        UpdatePostRequest request,
        CancellationToken cancellationToken = default);

    Task<ContentDeleteStatus> DeletePostAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CommentResponse>?> GetCommentsAsync(
        Guid postId,
        int page,
        int pageSize,
        Guid? parentCommentId = null,
        CancellationToken cancellationToken = default);

    Task<CommentMutationResult> AddCommentAsync(
        Guid userId,
        Guid postId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<CommentMutationResult> UpdateCommentAsync(
        Guid userId,
        Guid commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<ContentDeleteStatus> DeleteCommentAsync(
        Guid userId,
        Guid commentId,
        CancellationToken cancellationToken = default);
}

public enum PostMutationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    InvalidInput,
    CommunityNotFound,
    BranchNotFound
}

public sealed record PostMutationResult(
    PostMutationStatus Status,
    PostResponse? Post,
    string? ErrorMessage = null);

public enum CommentMutationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    InvalidInput,
    ParentCommentNotFound,
    ContentRejected,
    ModerationUnavailable
}

public sealed record CommentMutationResult(
    CommentMutationStatus Status,
    CommentResponse? Comment,
    string? ErrorMessage = null);

public enum ContentDeleteStatus
{
    Succeeded,
    NotFound,
    Forbidden
}
