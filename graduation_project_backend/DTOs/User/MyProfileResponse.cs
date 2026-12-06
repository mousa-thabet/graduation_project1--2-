namespace graduation_project_backend.DTOs.User;

public sealed class MyProfileResponse
{
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public string? AvatarUrl { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public StudyProfileResponse? StudyProfile { get; init; }
    public CommunityProfileResponse? CommunityProfile { get; init; }
}
