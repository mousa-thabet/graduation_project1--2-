namespace graduation_project_backend.DTOs.Media;

public sealed class MediaFileResponse
{
    public Guid Id { get; init; }
    public Guid? OwnerUserId { get; init; }
    public string Purpose { get; init; } = string.Empty;
    public string Visibility { get; init; } = string.Empty;
    public string OriginalFileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public int? DurationSeconds { get; init; }
    public string ContentUrl { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}
