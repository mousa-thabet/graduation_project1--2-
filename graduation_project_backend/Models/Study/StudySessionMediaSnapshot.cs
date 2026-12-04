using graduation_project_backend.Models.Media;

namespace graduation_project_backend.Models.Study;

public sealed class StudySessionMediaSnapshot
{
    public Guid Id { get; set; }
    public Guid StudySessionId { get; set; }
    public Guid? StudySessionSegmentId { get; set; }
    public Guid? LibraryItemId { get; set; }
    public Guid? MediaFileId { get; set; }
    public LibraryMediaType MediaType { get; set; }
    public StudySessionMediaSnapshotSource Source { get; set; }
    public string NameArSnapshot { get; set; } = string.Empty;
    public string? NameEnSnapshot { get; set; }
    public string? StorageKeySnapshot { get; set; }
    public string? BuiltInKey { get; set; }
    public StudySessionMediaSnapshotUsageKind UsageKind { get; set; }
    public DateTime CapturedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }

    public StudySession StudySession { get; set; } = null!;
    public StudySessionSegment? StudySessionSegment { get; set; }
    public LibraryItem? LibraryItem { get; set; }
    public MediaFile? MediaFile { get; set; }
}
