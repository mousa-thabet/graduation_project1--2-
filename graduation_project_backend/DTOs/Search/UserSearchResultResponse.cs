namespace graduation_project_backend.DTOs.Search;

public sealed class UserSearchResultResponse
{
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? Headline { get; init; }
    public Guid? AvatarMediaId { get; init; }
    public string? AvatarUrl { get; init; }
}
