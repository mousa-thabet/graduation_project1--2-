namespace graduation_project_backend.DTOs.User;

public sealed class CommunityProfileResponse
{
    public string Headline { get; init; } = string.Empty;
    public string Bio { get; init; } = string.Empty;
    public string University { get; init; } = string.Empty;
    public string Website { get; init; } = string.Empty;
    public DateTime JoinedAtUtc { get; init; }
    public Guid? CoverMediaId { get; init; }
    public string? CoverUrl { get; init; }
    public Guid? PinnedPostId { get; init; }
}
