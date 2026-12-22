using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Models.Media;

namespace graduation_project_backend.Services.Interfaces;

public interface IMediaService
{
    Task<MediaUploadResult> UploadAsync(
        Guid userId,
        bool isAdmin,
        UploadMediaRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<MediaFileResponse>> GetMyMediaAsync(
        Guid userId,
        int page,
        int pageSize,
        MediaPurpose? purpose = null,
        CancellationToken cancellationToken = default);

    Task<MediaReadResult> GetMetadataAsync(
        Guid mediaId,
        Guid? currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<MediaContentResult> OpenContentAsync(
        Guid mediaId,
        Guid? currentUserId,
        bool isAdmin,
        string? rangeHeader = null,
        string? ifRangeHeader = null,
        CancellationToken cancellationToken = default);

    Task<MediaDeleteStatus> DeleteAsync(
        Guid mediaId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}

public enum MediaUploadStatus
{
    Succeeded,
    InvalidInput,
    Forbidden
}

public sealed record MediaUploadResult(
    MediaUploadStatus Status,
    MediaFileResponse? Media,
    string? ErrorMessage = null);

public enum MediaAccessStatus
{
    Succeeded,
    NotFound,
    Unauthorized,
    Forbidden,
    StorageMissing
}

public sealed record MediaReadResult(
    MediaAccessStatus Status,
    MediaFileResponse? Media);

public sealed record MediaContentResult(
    MediaAccessStatus Status,
    Stream? ContentStream,
    string? ContentType,
    string? OriginalFileName,
    int StatusCode = 200,
    string? AcceptRanges = null,
    string? ContentRange = null,
    long? ContentLength = null,
    string? ETag = null,
    DateTimeOffset? LastModified = null);

public enum MediaDeleteStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    InUse
}
