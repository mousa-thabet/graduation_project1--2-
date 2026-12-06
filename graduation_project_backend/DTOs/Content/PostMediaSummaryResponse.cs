namespace graduation_project_backend.DTOs.Content;

public sealed class PostMediaSummaryResponse
{
    public Guid Id { get; init; }
    public Guid MediaId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string? Name { get; init; }
    public int SortOrder { get; init; }
}
