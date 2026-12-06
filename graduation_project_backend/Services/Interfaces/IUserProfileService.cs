using graduation_project_backend.DTOs.User;

namespace graduation_project_backend.Services.Interfaces;

public interface IUserProfileService
{
    Task<PublicUserProfileResponse?> GetPublicProfileAsync(
        Guid targetUserId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<MyProfileResponse?> GetMyProfileAsync(
        Guid currentUserId,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default);

    Task<ProfileMutationResult<MyProfileResponse>> UpdateMyProfileAsync(
        Guid currentUserId,
        IReadOnlyList<string> roles,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<StudyProfileResponse?> GetMyStudyProfileAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<ProfileMutationResult<StudyProfileResponse>> UpdateMyStudyProfileAsync(
        Guid currentUserId,
        UpdateStudyProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<CommunityProfileResponse?> GetMyCommunityProfileAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<ProfileMutationResult<CommunityProfileResponse>> UpdateMyCommunityProfileAsync(
        Guid currentUserId,
        UpdateCommunityProfileRequest request,
        CancellationToken cancellationToken = default);
}

public enum ProfileMutationStatus
{
    Succeeded,
    NotFound,
    InvalidInput,
    Forbidden
}

public sealed record ProfileMutationResult<T>(
    ProfileMutationStatus Status,
    T? Data,
    string? ErrorMessage = null);
