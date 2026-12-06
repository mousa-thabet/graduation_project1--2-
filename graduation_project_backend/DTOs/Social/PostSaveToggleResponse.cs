namespace graduation_project_backend.DTOs.Social;

public sealed class PostSaveToggleResponse
{
    public Guid PostId { get; init; }
    public bool IsSaved { get; init; }
    public int SaveCount { get; init; }
}
