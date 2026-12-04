using graduation_project_backend.Models.Study;

namespace graduation_project_backend.Models.Media;

public sealed class SessionLibraryItem
{
    public Guid StudySessionId { get; set; }
    public Guid LibraryItemId { get; set; }
    public DateTime AddedAtUtc { get; set; }

    public StudySession StudySession { get; set; } = null!;
    public LibraryItem LibraryItem { get; set; } = null!;
}
