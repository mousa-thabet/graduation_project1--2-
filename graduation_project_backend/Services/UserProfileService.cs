using graduation_project_backend.Data;
using graduation_project_backend.DTOs.User;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Models.Profile;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class UserProfileService : IUserProfileService
{
    private const int MaxDisplayNameLength = 200;
    private const int MaxHeadlineLength = 200;
    private const int MaxBioLength = 2000;
    private const int MaxUniversityLength = 200;
    private const int MaxLocationLength = 200;
    private const int MaxWebsiteLength = 500;

    private readonly ApplicationDbContext _dbContext;

    public UserProfileService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PublicUserProfileResponse?> GetPublicProfileAsync(
        Guid targetUserId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (currentUserId.HasValue && currentUserId.Value != targetUserId)
        {
            var hasActiveBlock = await _dbContext.Blocks
                .AsNoTracking()
                .AnyAsync(
                    block => block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId.Value && block.BlockedUserId == targetUserId)
                            || (block.BlockerId == targetUserId && block.BlockedUserId == currentUserId.Value)),
                    cancellationToken);

            if (hasActiveBlock)
            {
                return null;
            }
        }

        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == targetUserId && user.IsActive && !user.IsDeleted)
            .Select(user => new PublicUserProfileResponse
            {
                UserId = user.Id,
                UserName = user.UserName ?? string.Empty,
                DisplayName = user.DisplayName,
                AvatarMediaId = user.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == user.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? user.AvatarMediaId
                    : null,
                AvatarUrl = user.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == user.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? $"/api/media/{user.AvatarMediaId.Value}/content"
                    : null,
                CreatedAtUtc = user.CreatedAtUtc,
                StudyProfile = user.StudyProfile == null
                    ? null
                    : new StudyProfileResponse
                    {
                        Bio = user.StudyProfile.Bio,
                        University = user.StudyProfile.University,
                        Location = user.StudyProfile.Location,
                        Website = user.StudyProfile.Website,
                        JoinedAtUtc = user.StudyProfile.JoinedAtUtc,
                        CoverMediaId = user.StudyProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.StudyProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? user.StudyProfile.CoverMediaId
                            : null,
                        CoverUrl = user.StudyProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.StudyProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? $"/api/media/{user.StudyProfile.CoverMediaId.Value}/content"
                            : null,
                        PinnedPostId = user.StudyProfile.PinnedPostId.HasValue
                            && _dbContext.Posts.Any(post =>
                                post.Id == user.StudyProfile.PinnedPostId.Value
                                && post.AuthorId == user.Id
                                && post.Section == PostSection.Study
                                && post.DeletedAtUtc == null
                                && post.ModeratedAtUtc == null)
                            ? user.StudyProfile.PinnedPostId
                            : null
                    },
                CommunityProfile = user.CommunityProfile == null
                    ? null
                    : new CommunityProfileResponse
                    {
                        Headline = user.CommunityProfile.Headline,
                        Bio = user.CommunityProfile.Bio,
                        University = user.CommunityProfile.University,
                        Website = user.CommunityProfile.Website,
                        JoinedAtUtc = user.CommunityProfile.JoinedAtUtc,
                        CoverMediaId = user.CommunityProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.CommunityProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? user.CommunityProfile.CoverMediaId
                            : null,
                        CoverUrl = user.CommunityProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.CommunityProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? $"/api/media/{user.CommunityProfile.CoverMediaId.Value}/content"
                            : null,
                        PinnedPostId = user.CommunityProfile.PinnedPostId.HasValue
                            && _dbContext.Posts.Any(post =>
                                post.Id == user.CommunityProfile.PinnedPostId.Value
                                && post.AuthorId == user.Id
                                && post.Section == PostSection.Community
                                && post.DeletedAtUtc == null
                                && post.ModeratedAtUtc == null
                                && (post.CommunityId == null
                                    || (post.Community!.IsActive
                                        && (post.BranchId == null || post.Branch!.IsActive))))
                            ? user.CommunityProfile.PinnedPostId
                            : null
                    }
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<MyProfileResponse?> GetMyProfileAsync(
        Guid currentUserId,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default)
    {
        var row = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == currentUserId && user.IsActive && !user.IsDeleted)
            .Select(user => new
            {
                user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                user.DisplayName,
                AvatarMediaId = user.AvatarMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == user.AvatarMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.Avatar)
                    ? user.AvatarMediaId
                    : null,
                user.CreatedAtUtc,
                user.UpdatedAtUtc,
                StudyProfile = user.StudyProfile == null
                    ? null
                    : new StudyProfileResponse
                    {
                        Bio = user.StudyProfile.Bio,
                        University = user.StudyProfile.University,
                        Location = user.StudyProfile.Location,
                        Website = user.StudyProfile.Website,
                        JoinedAtUtc = user.StudyProfile.JoinedAtUtc,
                        CoverMediaId = user.StudyProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.StudyProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? user.StudyProfile.CoverMediaId
                            : null,
                        CoverUrl = user.StudyProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.StudyProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? $"/api/media/{user.StudyProfile.CoverMediaId.Value}/content"
                            : null,
                        PinnedPostId = user.StudyProfile.PinnedPostId.HasValue
                            && _dbContext.Posts.Any(post =>
                                post.Id == user.StudyProfile.PinnedPostId.Value
                                && post.AuthorId == user.Id
                                && post.Section == PostSection.Study
                                && post.DeletedAtUtc == null
                                && post.ModeratedAtUtc == null)
                            ? user.StudyProfile.PinnedPostId
                            : null
                    },
                CommunityProfile = user.CommunityProfile == null
                    ? null
                    : new CommunityProfileResponse
                    {
                        Headline = user.CommunityProfile.Headline,
                        Bio = user.CommunityProfile.Bio,
                        University = user.CommunityProfile.University,
                        Website = user.CommunityProfile.Website,
                        JoinedAtUtc = user.CommunityProfile.JoinedAtUtc,
                        CoverMediaId = user.CommunityProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.CommunityProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? user.CommunityProfile.CoverMediaId
                            : null,
                        CoverUrl = user.CommunityProfile.CoverMediaId.HasValue
                            && _dbContext.MediaFiles.Any(media =>
                                media.Id == user.CommunityProfile.CoverMediaId.Value
                                && media.DeletedAtUtc == null
                                && media.Purpose == MediaPurpose.ProfileCover)
                            ? $"/api/media/{user.CommunityProfile.CoverMediaId.Value}/content"
                            : null,
                        PinnedPostId = user.CommunityProfile.PinnedPostId.HasValue
                            && _dbContext.Posts.Any(post =>
                                post.Id == user.CommunityProfile.PinnedPostId.Value
                                && post.AuthorId == user.Id
                                && post.Section == PostSection.Community
                                && post.DeletedAtUtc == null
                                && post.ModeratedAtUtc == null
                                && (post.CommunityId == null
                                    || (post.Community!.IsActive
                                        && (post.BranchId == null || post.Branch!.IsActive))))
                            ? user.CommunityProfile.PinnedPostId
                            : null
                    }
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new MyProfileResponse
        {
            UserId = row.Id,
            UserName = row.UserName,
            Email = row.Email,
            DisplayName = row.DisplayName,
            AvatarMediaId = row.AvatarMediaId,
            AvatarUrl = row.AvatarMediaId.HasValue ? $"/api/media/{row.AvatarMediaId.Value}/content" : null,
            Roles = roles,
            CreatedAtUtc = row.CreatedAtUtc,
            UpdatedAtUtc = row.UpdatedAtUtc,
            StudyProfile = row.StudyProfile,
            CommunityProfile = row.CommunityProfile
        };
    }

    public async Task<ProfileMutationResult<MyProfileResponse>> UpdateMyProfileAsync(
        Guid currentUserId,
        IReadOnlyList<string> roles,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var trimmedDisplayName = request.DisplayName.Trim();
        if (string.IsNullOrWhiteSpace(trimmedDisplayName) || trimmedDisplayName.Length > MaxDisplayNameLength)
        {
            return new ProfileMutationResult<MyProfileResponse>(
                ProfileMutationStatus.InvalidInput,
                null,
                $"DisplayName must be between 1 and {MaxDisplayNameLength} characters.");
        }

        var mediaValidation = await ValidateMediaFileAsync(
            currentUserId,
            request.AvatarMediaId,
            MediaPurpose.Avatar,
            cancellationToken);

        if (mediaValidation.Status != ProfileMutationStatus.Succeeded)
        {
            return new ProfileMutationResult<MyProfileResponse>(
                mediaValidation.Status,
                null,
                mediaValidation.ErrorMessage);
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(item => item.Id == currentUserId && item.IsActive && !item.IsDeleted, cancellationToken);

        if (user is null)
        {
            return new ProfileMutationResult<MyProfileResponse>(
                ProfileMutationStatus.NotFound,
                null,
                "User not found.");
        }

        user.DisplayName = trimmedDisplayName;
        user.AvatarMediaId = request.AvatarMediaId;
        user.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetMyProfileAsync(currentUserId, roles, cancellationToken);
        return new ProfileMutationResult<MyProfileResponse>(ProfileMutationStatus.Succeeded, updated);
    }

    public Task<StudyProfileResponse?> GetMyStudyProfileAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserStudyProfiles
            .AsNoTracking()
            .Where(profile => profile.UserId == currentUserId && profile.User.IsActive && !profile.User.IsDeleted)
            .Select(profile => new StudyProfileResponse
            {
                Bio = profile.Bio,
                University = profile.University,
                Location = profile.Location,
                Website = profile.Website,
                JoinedAtUtc = profile.JoinedAtUtc,
                CoverMediaId = profile.CoverMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == profile.CoverMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.ProfileCover)
                    ? profile.CoverMediaId
                    : null,
                CoverUrl = profile.CoverMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == profile.CoverMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.ProfileCover)
                    ? $"/api/media/{profile.CoverMediaId.Value}/content"
                    : null,
                PinnedPostId = profile.PinnedPostId.HasValue
                    && _dbContext.Posts.Any(post =>
                        post.Id == profile.PinnedPostId.Value
                        && post.AuthorId == profile.UserId
                        && post.Section == PostSection.Study
                        && post.DeletedAtUtc == null
                        && post.ModeratedAtUtc == null)
                    ? profile.PinnedPostId
                    : null
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProfileMutationResult<StudyProfileResponse>> UpdateMyStudyProfileAsync(
        Guid currentUserId,
        UpdateStudyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeOptionalText(request.Bio, MaxBioLength, "Bio", out var bio, out var error)
            || !TryNormalizeOptionalText(request.University, MaxUniversityLength, "University", out var university, out error)
            || !TryNormalizeOptionalText(request.Location, MaxLocationLength, "Location", out var location, out error)
            || !TryNormalizeOptionalWebsite(request.Website, out var website, out error))
        {
            return new ProfileMutationResult<StudyProfileResponse>(ProfileMutationStatus.InvalidInput, null, error);
        }

        var coverValidation = await ValidateMediaFileAsync(
            currentUserId,
            request.CoverMediaId,
            MediaPurpose.ProfileCover,
            cancellationToken);

        if (coverValidation.Status != ProfileMutationStatus.Succeeded)
        {
            return new ProfileMutationResult<StudyProfileResponse>(
                coverValidation.Status,
                null,
                coverValidation.ErrorMessage);
        }

        var pinnedValidation = await ValidatePinnedPostAsync(
            currentUserId,
            request.PinnedPostId,
            PostSection.Study,
            cancellationToken);

        if (pinnedValidation.Status != ProfileMutationStatus.Succeeded)
        {
            return new ProfileMutationResult<StudyProfileResponse>(
                pinnedValidation.Status,
                null,
                pinnedValidation.ErrorMessage);
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(item => item.Id == currentUserId && item.IsActive && !item.IsDeleted)
            .Select(item => new { item.Id, item.CreatedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return new ProfileMutationResult<StudyProfileResponse>(
                ProfileMutationStatus.NotFound,
                null,
                "User not found.");
        }

        var profile = await _dbContext.UserStudyProfiles
            .FirstOrDefaultAsync(item => item.UserId == currentUserId, cancellationToken);

        if (profile is null)
        {
            profile = new UserStudyProfile
            {
                UserId = currentUserId,
                JoinedAtUtc = user.CreatedAtUtc
            };
            _dbContext.UserStudyProfiles.Add(profile);
        }

        profile.Bio = bio;
        profile.University = university;
        profile.Location = location;
        profile.Website = website;
        profile.CoverMediaId = request.CoverMediaId;
        profile.PinnedPostId = request.PinnedPostId;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetMyStudyProfileAsync(currentUserId, cancellationToken);
        return new ProfileMutationResult<StudyProfileResponse>(ProfileMutationStatus.Succeeded, updated);
    }

    public Task<CommunityProfileResponse?> GetMyCommunityProfileAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserCommunityProfiles
            .AsNoTracking()
            .Where(profile => profile.UserId == currentUserId && profile.User.IsActive && !profile.User.IsDeleted)
            .Select(profile => new CommunityProfileResponse
            {
                Headline = profile.Headline,
                Bio = profile.Bio,
                University = profile.University,
                Website = profile.Website,
                JoinedAtUtc = profile.JoinedAtUtc,
                CoverMediaId = profile.CoverMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == profile.CoverMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.ProfileCover)
                    ? profile.CoverMediaId
                    : null,
                CoverUrl = profile.CoverMediaId.HasValue
                    && _dbContext.MediaFiles.Any(media =>
                        media.Id == profile.CoverMediaId.Value
                        && media.DeletedAtUtc == null
                        && media.Purpose == MediaPurpose.ProfileCover)
                    ? $"/api/media/{profile.CoverMediaId.Value}/content"
                    : null,
                PinnedPostId = profile.PinnedPostId.HasValue
                    && _dbContext.Posts.Any(post =>
                        post.Id == profile.PinnedPostId.Value
                        && post.AuthorId == profile.UserId
                        && post.Section == PostSection.Community
                        && post.DeletedAtUtc == null
                        && post.ModeratedAtUtc == null
                        && (post.CommunityId == null
                            || (post.Community!.IsActive
                                && (post.BranchId == null || post.Branch!.IsActive))))
                    ? profile.PinnedPostId
                    : null
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProfileMutationResult<CommunityProfileResponse>> UpdateMyCommunityProfileAsync(
        Guid currentUserId,
        UpdateCommunityProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeOptionalText(request.Headline, MaxHeadlineLength, "Headline", out var headline, out var error)
            || !TryNormalizeOptionalText(request.Bio, MaxBioLength, "Bio", out var bio, out error)
            || !TryNormalizeOptionalText(request.University, MaxUniversityLength, "University", out var university, out error)
            || !TryNormalizeOptionalWebsite(request.Website, out var website, out error))
        {
            return new ProfileMutationResult<CommunityProfileResponse>(ProfileMutationStatus.InvalidInput, null, error);
        }

        var coverValidation = await ValidateMediaFileAsync(
            currentUserId,
            request.CoverMediaId,
            MediaPurpose.ProfileCover,
            cancellationToken);

        if (coverValidation.Status != ProfileMutationStatus.Succeeded)
        {
            return new ProfileMutationResult<CommunityProfileResponse>(
                coverValidation.Status,
                null,
                coverValidation.ErrorMessage);
        }

        var pinnedValidation = await ValidatePinnedPostAsync(
            currentUserId,
            request.PinnedPostId,
            PostSection.Community,
            cancellationToken);

        if (pinnedValidation.Status != ProfileMutationStatus.Succeeded)
        {
            return new ProfileMutationResult<CommunityProfileResponse>(
                pinnedValidation.Status,
                null,
                pinnedValidation.ErrorMessage);
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(item => item.Id == currentUserId && item.IsActive && !item.IsDeleted)
            .Select(item => new { item.Id, item.CreatedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return new ProfileMutationResult<CommunityProfileResponse>(
                ProfileMutationStatus.NotFound,
                null,
                "User not found.");
        }

        var profile = await _dbContext.UserCommunityProfiles
            .FirstOrDefaultAsync(item => item.UserId == currentUserId, cancellationToken);

        if (profile is null)
        {
            profile = new UserCommunityProfile
            {
                UserId = currentUserId,
                JoinedAtUtc = user.CreatedAtUtc
            };
            _dbContext.UserCommunityProfiles.Add(profile);
        }

        profile.Headline = headline;
        profile.Bio = bio;
        profile.University = university;
        profile.Website = website;
        profile.CoverMediaId = request.CoverMediaId;
        profile.PinnedPostId = request.PinnedPostId;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetMyCommunityProfileAsync(currentUserId, cancellationToken);
        return new ProfileMutationResult<CommunityProfileResponse>(ProfileMutationStatus.Succeeded, updated);
    }

    private async Task<(ProfileMutationStatus Status, string? ErrorMessage)> ValidateMediaFileAsync(
        Guid currentUserId,
        Guid? mediaId,
        MediaPurpose expectedPurpose,
        CancellationToken cancellationToken)
    {
        if (!mediaId.HasValue)
        {
            return (ProfileMutationStatus.Succeeded, null);
        }

        if (mediaId.Value == Guid.Empty)
        {
            return (ProfileMutationStatus.InvalidInput, "Invalid media ID.");
        }

        var media = await _dbContext.MediaFiles
            .AsNoTracking()
            .Where(item => item.Id == mediaId.Value && item.DeletedAtUtc == null)
            .Select(item => new
            {
                item.OwnerUserId,
                item.Purpose,
                item.ContentType
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (media is null)
        {
            return (ProfileMutationStatus.InvalidInput, "Media file was not found or has been deleted.");
        }

        if (!media.OwnerUserId.HasValue || media.OwnerUserId.Value != currentUserId)
        {
            return (ProfileMutationStatus.Forbidden, "You can only use media files that you own.");
        }

        if (media.Purpose != expectedPurpose)
        {
            return (ProfileMutationStatus.InvalidInput, $"Media file purpose must be '{expectedPurpose}'.");
        }

        if (!media.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return (ProfileMutationStatus.InvalidInput, "Selected media file must be an image.");
        }

        return (ProfileMutationStatus.Succeeded, null);
    }

    private async Task<(ProfileMutationStatus Status, string? ErrorMessage)> ValidatePinnedPostAsync(
        Guid currentUserId,
        Guid? pinnedPostId,
        PostSection expectedSection,
        CancellationToken cancellationToken)
    {
        if (!pinnedPostId.HasValue)
        {
            return (ProfileMutationStatus.Succeeded, null);
        }

        if (pinnedPostId.Value == Guid.Empty)
        {
            return (ProfileMutationStatus.InvalidInput, "Invalid pinned post ID.");
        }

        var post = await _dbContext.Posts
            .AsNoTracking()
            .Where(item => item.Id == pinnedPostId.Value
                && item.DeletedAtUtc == null
                && item.ModeratedAtUtc == null
                && (item.CommunityId == null
                    || (item.Community!.IsActive
                        && (item.BranchId == null || item.Branch!.IsActive))))
            .Select(item => new
            {
                item.AuthorId,
                item.Section
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (post is null)
        {
            return (ProfileMutationStatus.InvalidInput, "Pinned post was not found or is not visible.");
        }

        if (post.AuthorId != currentUserId)
        {
            return (ProfileMutationStatus.Forbidden, "You can only pin your own posts.");
        }

        if (post.Section != expectedSection)
        {
            return (ProfileMutationStatus.InvalidInput, $"Pinned post must belong to the '{expectedSection}' section.");
        }

        return (ProfileMutationStatus.Succeeded, null);
    }

    private static bool TryNormalizeOptionalText(
        string? rawValue,
        int maxLength,
        string fieldName,
        out string normalized,
        out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            normalized = string.Empty;
            errorMessage = null;
            return true;
        }

        var trimmed = rawValue.Trim();
        if (trimmed.Length > maxLength)
        {
            normalized = string.Empty;
            errorMessage = $"{fieldName} must be {maxLength} characters or fewer.";
            return false;
        }

        normalized = trimmed;
        errorMessage = null;
        return true;
    }

    private static bool TryNormalizeOptionalWebsite(
        string? rawValue,
        out string normalized,
        out string? errorMessage)
    {
        if (!TryNormalizeOptionalText(rawValue, MaxWebsiteLength, "Website", out normalized, out errorMessage))
        {
            return false;
        }

        if (string.IsNullOrEmpty(normalized))
        {
            return true;
        }

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            normalized = string.Empty;
            errorMessage = "Website must be a valid http or https URL.";
            return false;
        }

        return true;
    }
}
