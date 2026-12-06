using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Media;

public sealed class MediaFile
{
    public Guid Id { get; set; }
    public Guid? OwnerUserId { get; set; }
    public MediaVisibility Visibility { get; set; } = MediaVisibility.Private;
    public MediaPurpose Purpose { get; set; } = MediaPurpose.General;
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int? DurationSeconds { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public ApplicationUser? OwnerUser { get; set; }
}
