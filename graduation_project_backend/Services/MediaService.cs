using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Media;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class MediaService : IMediaService
{
    private const int MaxPageSize = 50;
    private const int MaxOriginalFileNameLength = 260;

    private const long MaxImageBytes = 10L * 1024 * 1024;
    private const long MaxAudioBytes = 15L * 1024 * 1024;
    private const long MaxVideoBytes = 60L * 1024 * 1024;
    private const long MaxDocumentBytes = 10L * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, AllowedFileRule> AllowedFilesByExtension =
        new Dictionary<string, AllowedFileRule>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new(MediaKind.Image, "image/jpeg", ["image/jpeg"], MaxImageBytes),
            [".jpeg"] = new(MediaKind.Image, "image/jpeg", ["image/jpeg"], MaxImageBytes),
            [".png"] = new(MediaKind.Image, "image/png", ["image/png"], MaxImageBytes),
            [".webp"] = new(MediaKind.Image, "image/webp", ["image/webp"], MaxImageBytes),
            [".gif"] = new(MediaKind.Image, "image/gif", ["image/gif"], MaxImageBytes),

            [".mp3"] = new(MediaKind.Audio, "audio/mpeg", ["audio/mpeg", "audio/mp3"], MaxAudioBytes),
            [".wav"] = new(MediaKind.Audio, "audio/wav", ["audio/wav", "audio/x-wav", "audio/wave"], MaxAudioBytes),
            [".ogg"] = new(MediaKind.Audio, "audio/ogg", ["audio/ogg", "application/ogg"], MaxAudioBytes),
            [".m4a"] = new(MediaKind.Audio, "audio/mp4", ["audio/mp4", "audio/x-m4a"], MaxAudioBytes),

            [".mp4"] = new(MediaKind.Video, "video/mp4", ["video/mp4"], MaxVideoBytes),
            [".webm"] = new(MediaKind.Video, "video/webm", ["video/webm", "audio/webm"], MaxVideoBytes),

            [".pdf"] = new(MediaKind.Document, "application/pdf", ["application/pdf"], MaxDocumentBytes)
        };

    private readonly ApplicationDbContext _dbContext;
    private readonly IMediaStorage _mediaStorage;

    public MediaService(ApplicationDbContext dbContext, IMediaStorage mediaStorage)
    {
        _dbContext = dbContext;
        _mediaStorage = mediaStorage;
    }

    public async Task<MediaUploadResult> UploadAsync(
        Guid userId,
        bool isAdmin,
        UploadMediaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.File is null || request.File.Length <= 0)
        {
            return new MediaUploadResult(MediaUploadStatus.InvalidInput, null, "File cannot be empty.");
        }

        if (!TryParseEnumName<MediaPurpose>(request.Purpose, out var purpose))
        {
            return new MediaUploadResult(MediaUploadStatus.InvalidInput, null, "Invalid media purpose.");
        }

        var visibility = MediaVisibility.Private;
        if (!string.IsNullOrWhiteSpace(request.Visibility))
        {
            if (!TryParseEnumName<MediaVisibility>(request.Visibility, out visibility))
            {
                return new MediaUploadResult(MediaUploadStatus.InvalidInput, null, "Invalid media visibility.");
            }
        }

        if (purpose == MediaPurpose.BadgeProof && visibility == MediaVisibility.Public)
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                "Badge proof media must always be private.");
        }

        if (!isAdmin && visibility == MediaVisibility.Public)
        {
            return new MediaUploadResult(
                MediaUploadStatus.Forbidden,
                null,
                "Standard uploads must start as Private until linked to a public resource.");
        }

        if (request.DurationSeconds.HasValue && request.DurationSeconds.Value <= 0)
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                "DurationSeconds must be greater than zero.");
        }

        var safeFileName = Path.GetFileName(request.File.FileName).Trim();
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName.Length > MaxOriginalFileNameLength)
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                $"File name must be between 1 and {MaxOriginalFileNameLength} characters.");
        }

        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedFilesByExtension.TryGetValue(extension, out var fileRule))
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                "Unsupported file extension.");
        }

        if (request.File.Length > fileRule.MaxBytes)
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                $"File exceeds the maximum allowed size of {fileRule.MaxBytes / (1024 * 1024)} MB.");
        }

        var declaredContentType = NormalizeContentType(request.File.ContentType);
        if (string.IsNullOrWhiteSpace(declaredContentType) ||
            !fileRule.AllowedContentTypes.Contains(declaredContentType, StringComparer.OrdinalIgnoreCase))
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                "File content type is not allowed or does not match its extension.");
        }

        if (!IsKindAllowedForPurpose(fileRule.Kind, purpose))
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                $"Files of type {fileRule.Kind} are not allowed for purpose '{purpose}'.");
        }

        var storageKey = MediaStorageKey.Create(extension);
        long actualBytes;
        string? bufferedTempPath = null;

        try
        {
            await using var uploadStream = request.File.OpenReadStream();
            Stream sourceStream = uploadStream;

            if (!uploadStream.CanSeek)
            {
                bufferedTempPath = Path.Combine(Path.GetTempPath(), $"areatk-upload-{Guid.NewGuid():N}.tmp");
                await using (var bufferFile = new FileStream(
                    bufferedTempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 64 * 1024,
                    options: FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await CopyWithLimitAsync(uploadStream, bufferFile, fileRule.MaxBytes, cancellationToken);
                }

                sourceStream = new FileStream(
                    bufferedTempPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 64 * 1024,
                    options: FileOptions.Asynchronous | FileOptions.SequentialScan);
            }

            try
            {
                if (sourceStream.Length <= 0 || sourceStream.Length > fileRule.MaxBytes)
                {
                    return new MediaUploadResult(
                        MediaUploadStatus.InvalidInput,
                        null,
                        "File size is outside allowed bounds.");
                }

                actualBytes = sourceStream.Length;

                var headerBytes = new byte[16];
                var headerLength = await ReadHeaderAsync(sourceStream, headerBytes, cancellationToken);
                if (!HasValidSignature(extension, headerBytes.AsSpan(0, headerLength)))
                {
                    return new MediaUploadResult(
                        MediaUploadStatus.InvalidInput,
                        null,
                        "File content signature does not match the declared file type.");
                }

                sourceStream.Position = 0;
                await _mediaStorage.SaveAsync(storageKey, sourceStream, cancellationToken);
            }
            finally
            {
                if (!ReferenceEquals(sourceStream, uploadStream))
                {
                    await sourceStream.DisposeAsync();
                }
            }
        }
        catch (InvalidOperationException ex) when (ex.Message == "PayloadTooLarge")
        {
            return new MediaUploadResult(
                MediaUploadStatus.InvalidInput,
                null,
                $"File exceeds the maximum allowed size of {fileRule.MaxBytes / (1024 * 1024)} MB.");
        }
        finally
        {
            if (bufferedTempPath is not null)
            {
                TryDeleteFile(bufferedTempPath);
            }
        }

        var canonicalContentType = string.Equals(extension, ".webm", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(declaredContentType, "audio/webm", StringComparison.OrdinalIgnoreCase)
            ? "audio/webm"
            : fileRule.CanonicalContentType;

        var mediaFile = new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = userId,
            Visibility = visibility,
            Purpose = purpose,
            StorageKey = storageKey,
            OriginalFileName = safeFileName,
            ContentType = canonicalContentType,
            SizeBytes = actualBytes,
            DurationSeconds = request.DurationSeconds,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.MediaFiles.Add(mediaFile);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            try
            {
                await _mediaStorage.DeleteAsync(storageKey, CancellationToken.None);
            }
            catch
            {
            }

            throw;
        }

        return new MediaUploadResult(MediaUploadStatus.Succeeded, ToResponse(mediaFile));
    }

    public async Task<PagedResponse<MediaFileResponse>> GetMyMediaAsync(
        Guid userId,
        int page,
        int pageSize,
        MediaPurpose? purpose = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        var query = _dbContext.MediaFiles
            .AsNoTracking()
            .Where(mediaFile => mediaFile.OwnerUserId == userId && mediaFile.DeletedAtUtc == null);

        if (purpose.HasValue)
        {
            query = query.Where(mediaFile => mediaFile.Purpose == purpose.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(mediaFile => mediaFile.CreatedAtUtc)
                .ThenByDescending(mediaFile => mediaFile.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(mediaFile => new MediaFileResponse
                {
                    Id = mediaFile.Id,
                    OwnerUserId = mediaFile.OwnerUserId,
                    Purpose = mediaFile.Purpose.ToString(),
                    Visibility = mediaFile.Visibility.ToString(),
                    OriginalFileName = mediaFile.OriginalFileName,
                    ContentType = mediaFile.ContentType,
                    SizeBytes = mediaFile.SizeBytes,
                    DurationSeconds = mediaFile.DurationSeconds,
                    ContentUrl = $"/api/media/{mediaFile.Id}/content",
                    CreatedAtUtc = mediaFile.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new PagedResponse<MediaFileResponse>
        {
            Items = items,
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = normalizedPage < totalPages,
            HasPreviousPage = normalizedPage > 1 && totalPages > 0
        };
    }

    public async Task<MediaReadResult> GetMetadataAsync(
        Guid mediaId,
        Guid? currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var (status, mediaFile) = await AuthorizeReadAsync(mediaId, currentUserId, isAdmin, cancellationToken);
        if (status != MediaAccessStatus.Succeeded || mediaFile is null)
        {
            return new MediaReadResult(status, null);
        }

        return new MediaReadResult(MediaAccessStatus.Succeeded, ToResponse(mediaFile));
    }

    public async Task<MediaContentResult> OpenContentAsync(
        Guid mediaId,
        Guid? currentUserId,
        bool isAdmin,
        string? rangeHeader = null,
        string? ifRangeHeader = null,
        CancellationToken cancellationToken = default)
    {
        var (status, mediaFile) = await AuthorizeReadAsync(mediaId, currentUserId, isAdmin, cancellationToken);
        if (status != MediaAccessStatus.Succeeded || mediaFile is null)
        {
            return new MediaContentResult(status, null, null, null);
        }

        try
        {
            var readRequest = new MediaReadRequest(
                RangeHeader: string.IsNullOrWhiteSpace(rangeHeader) ? null : rangeHeader.Trim(),
                IfRangeHeader: string.IsNullOrWhiteSpace(ifRangeHeader) ? null : ifRangeHeader.Trim());

            var readResponse = await _mediaStorage.OpenReadAsync(
                mediaFile.StorageKey,
                readRequest,
                cancellationToken);

            return new MediaContentResult(
                MediaAccessStatus.Succeeded,
                readResponse.ContentStream,
                mediaFile.ContentType,
                mediaFile.OriginalFileName,
                readResponse.StatusCode,
                readResponse.AcceptRanges,
                readResponse.ContentRange,
                readResponse.ContentLength,
                readResponse.ETag,
                readResponse.LastModified);
        }
        catch (FileNotFoundException)
        {
            return new MediaContentResult(MediaAccessStatus.StorageMissing, null, null, null);
        }
        catch (DirectoryNotFoundException)
        {
            return new MediaContentResult(MediaAccessStatus.StorageMissing, null, null, null);
        }
    }

    public async Task<MediaDeleteStatus> DeleteAsync(
        Guid mediaId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var mediaFile = await _dbContext.MediaFiles
            .FirstOrDefaultAsync(item => item.Id == mediaId && item.DeletedAtUtc == null, cancellationToken);

        if (mediaFile is null)
        {
            return MediaDeleteStatus.NotFound;
        }

        if (!mediaFile.OwnerUserId.HasValue || mediaFile.OwnerUserId.Value != currentUserId)
        {
            return MediaDeleteStatus.Forbidden;
        }

        if (await IsMediaReferencedAsync(mediaId, cancellationToken))
        {
            return MediaDeleteStatus.InUse;
        }

        mediaFile.DeletedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MediaDeleteStatus.Succeeded;
    }

    private async Task<(MediaAccessStatus Status, MediaFile? MediaFile)> AuthorizeReadAsync(
        Guid mediaId,
        Guid? currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var mediaFile = await _dbContext.MediaFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == mediaId && item.DeletedAtUtc == null, cancellationToken);

        if (mediaFile is null)
        {
            return (MediaAccessStatus.NotFound, null);
        }

        if (isAdmin || (mediaFile.OwnerUserId.HasValue && currentUserId == mediaFile.OwnerUserId.Value))
        {
            return (MediaAccessStatus.Succeeded, mediaFile);
        }

        if (mediaFile.Purpose == MediaPurpose.BadgeProof)
        {
            if (currentUserId.HasValue &&
                await _dbContext.BadgeRequests.AsNoTracking().AnyAsync(
                    request => request.ProofMediaId == mediaId && request.ApplicantId == currentUserId.Value,
                    cancellationToken))
            {
                return (MediaAccessStatus.Succeeded, mediaFile);
            }

            return (currentUserId.HasValue ? MediaAccessStatus.Forbidden : MediaAccessStatus.Unauthorized, null);
        }

        if (await _dbContext.BadgeRequests.AsNoTracking().AnyAsync(
            request => request.ProofMediaId == mediaId,
            cancellationToken))
        {
            if (currentUserId.HasValue &&
                await _dbContext.BadgeRequests.AsNoTracking().AnyAsync(
                    request => request.ProofMediaId == mediaId && request.ApplicantId == currentUserId.Value,
                    cancellationToken))
            {
                return (MediaAccessStatus.Succeeded, mediaFile);
            }

            return (currentUserId.HasValue ? MediaAccessStatus.Forbidden : MediaAccessStatus.Unauthorized, null);
        }

        if (mediaFile.Visibility == MediaVisibility.Public ||
            await HasActivePublicReferenceAsync(mediaId, cancellationToken))
        {
            return (MediaAccessStatus.Succeeded, mediaFile);
        }

        return (currentUserId.HasValue ? MediaAccessStatus.Forbidden : MediaAccessStatus.Unauthorized, null);
    }

    private async Task<bool> HasActivePublicReferenceAsync(Guid mediaId, CancellationToken cancellationToken)
    {
        if (await _dbContext.Users.AsNoTracking().AnyAsync(
            user => user.AvatarMediaId == mediaId && user.IsActive && !user.IsDeleted,
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.UserStudyProfiles.AsNoTracking().AnyAsync(
            profile => profile.CoverMediaId == mediaId && profile.User.IsActive && !profile.User.IsDeleted,
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.UserCommunityProfiles.AsNoTracking().AnyAsync(
            profile => profile.CoverMediaId == mediaId && profile.User.IsActive && !profile.User.IsDeleted,
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.PostMedia.AsNoTracking().AnyAsync(
            media => media.MediaId == mediaId
                && media.Post.DeletedAtUtc == null
                && media.Post.ModeratedAtUtc == null
                && (media.Post.CommunityId == null
                    || (media.Post.Community!.IsActive
                        && (media.Post.BranchId == null || media.Post.Branch!.IsActive))),
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.Posts.AsNoTracking().AnyAsync(
            post => post.LiveThumbnailMediaId == mediaId
                && post.DeletedAtUtc == null
                && post.ModeratedAtUtc == null
                && (post.CommunityId == null
                    || (post.Community!.IsActive
                        && (post.BranchId == null || post.Branch!.IsActive))),
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.CourseLessons.AsNoTracking().AnyAsync(
            lesson => lesson.VideoMediaId == mediaId
                && lesson.Course.Status == CourseStatus.Published
                && lesson.Course.DeletedAtUtc == null
                && lesson.Course.Community.IsActive
                && (lesson.Course.BranchId == null || lesson.Course.Branch!.IsActive),
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.ExamQuestions.AsNoTracking().AnyAsync(
            question => question.ImageMediaId == mediaId
                && question.ExamVersion.Exam.Status == Models.Exam.ExamStatus.Published
                && question.ExamVersion.Exam.DeletedAtUtc == null
                && question.ExamVersion.Exam.Community.IsActive
                && (question.ExamVersion.Exam.BranchId == null || question.ExamVersion.Exam.Branch!.IsActive),
            cancellationToken))
        {
            return true;
        }

        if (await _dbContext.LibraryItems.AsNoTracking().AnyAsync(
            item => item.MediaFileId == mediaId && item.ReviewStatus == LibraryItemReviewStatus.Approved,
            cancellationToken))
        {
            return true;
        }

        return false;
    }

    private async Task<bool> IsMediaReferencedAsync(Guid mediaId, CancellationToken cancellationToken)
    {
        return await _dbContext.PostMedia.AsNoTracking().AnyAsync(x => x.MediaId == mediaId, cancellationToken)
            || await _dbContext.Posts.AsNoTracking().AnyAsync(x => x.LiveThumbnailMediaId == mediaId, cancellationToken)
            || await _dbContext.LibraryItems.AsNoTracking().AnyAsync(x => x.MediaFileId == mediaId, cancellationToken)
            || await _dbContext.StudySessionMediaSnapshots.AsNoTracking().AnyAsync(x => x.MediaFileId == mediaId, cancellationToken)
            || await _dbContext.CourseLessons.AsNoTracking().AnyAsync(x => x.VideoMediaId == mediaId, cancellationToken)
            || await _dbContext.ExamQuestions.AsNoTracking().AnyAsync(x => x.ImageMediaId == mediaId, cancellationToken)
            || await _dbContext.BadgeRequests.AsNoTracking().AnyAsync(x => x.ProofMediaId == mediaId, cancellationToken)
            || await _dbContext.Users.AsNoTracking().AnyAsync(x => x.AvatarMediaId == mediaId, cancellationToken)
            || await _dbContext.UserStudyProfiles.AsNoTracking().AnyAsync(x => x.CoverMediaId == mediaId, cancellationToken)
            || await _dbContext.UserCommunityProfiles.AsNoTracking().AnyAsync(x => x.CoverMediaId == mediaId, cancellationToken);
    }

    private static MediaFileResponse ToResponse(MediaFile mediaFile)
    {
        return new MediaFileResponse
        {
            Id = mediaFile.Id,
            OwnerUserId = mediaFile.OwnerUserId,
            Purpose = mediaFile.Purpose.ToString(),
            Visibility = mediaFile.Visibility.ToString(),
            OriginalFileName = mediaFile.OriginalFileName,
            ContentType = mediaFile.ContentType,
            SizeBytes = mediaFile.SizeBytes,
            DurationSeconds = mediaFile.DurationSeconds,
            ContentUrl = $"/api/media/{mediaFile.Id}/content",
            CreatedAtUtc = mediaFile.CreatedAtUtc
        };
    }

    private static bool TryParseEnumName<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value) || int.TryParse(value, out _))
        {
            parsed = default;
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out parsed) && Enum.IsDefined(parsed);
    }

    private static string NormalizeContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return string.Empty;
        }

        var semicolonIndex = contentType.IndexOf(';', StringComparison.Ordinal);
        var mediaType = semicolonIndex >= 0 ? contentType[..semicolonIndex] : contentType;
        return mediaType.Trim().ToLowerInvariant();
    }

    private static bool IsKindAllowedForPurpose(MediaKind kind, MediaPurpose purpose)
    {
        return purpose switch
        {
            MediaPurpose.Avatar or
            MediaPurpose.ProfileCover or
            MediaPurpose.LiveThumbnail or
            MediaPurpose.ExamQuestionImage => kind == MediaKind.Image,

            MediaPurpose.CourseLessonVideo => kind == MediaKind.Video,

            MediaPurpose.BadgeProof => kind is MediaKind.Image or MediaKind.Document,

            MediaPurpose.PostAttachment or
            MediaPurpose.LibraryAsset => kind is MediaKind.Image or MediaKind.Video or MediaKind.Audio,

            MediaPurpose.General => true,
            _ => false
        };
    }

    private static async Task CopyWithLimitAsync(
        Stream source,
        Stream destination,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[64 * 1024];
        long totalRead = 0;

        while (true)
        {
            var bytesRead = await source.ReadAsync(buffer, cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            totalRead += bytesRead;
            if (totalRead > maxBytes)
            {
                throw new InvalidOperationException("PayloadTooLarge");
            }

            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }
    }

    private static async Task<int> ReadHeaderAsync(
        Stream stream,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    private static bool HasValidSignature(string extension, ReadOnlySpan<byte> header)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header.Length >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".gif" => header.Length >= 6 &&
                      header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
                      header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9') && header[5] == (byte)'a',
            ".webp" => header.Length >= 12 &&
                       header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                       header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P',
            ".wav" => header.Length >= 12 &&
                      header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                      header[8] == (byte)'W' && header[9] == (byte)'A' && header[10] == (byte)'V' && header[11] == (byte)'E',
            ".ogg" => header.Length >= 4 &&
                      header[0] == (byte)'O' && header[1] == (byte)'g' && header[2] == (byte)'g' && header[3] == (byte)'S',
            ".mp3" => (header.Length >= 3 && header[0] == (byte)'I' && header[1] == (byte)'D' && header[2] == (byte)'3') ||
                      (header.Length >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0),
            ".mp4" or ".m4a" => header.Length >= 8 &&
                                header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' && header[7] == (byte)'p',
            ".webm" => header.Length >= 4 &&
                       header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
            ".pdf" => header.Length >= 5 &&
                      header[0] == (byte)'%' && header[1] == (byte)'P' && header[2] == (byte)'D' &&
                      header[3] == (byte)'F' && header[4] == (byte)'-',
            _ => false
        };
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private enum MediaKind
    {
        Image,
        Audio,
        Video,
        Document
    }

    private sealed record AllowedFileRule(
        MediaKind Kind,
        string CanonicalContentType,
        string[] AllowedContentTypes,
        long MaxBytes);
}
