using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Study;

public sealed class StudyRoom
{
    public Guid Id { get; set; }
    public Guid HostUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public int FocusMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public bool IsRecorded { get; set; }
    public StudyRoomStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public ApplicationUser HostUser { get; set; } = null!;
    public ICollection<StudyRoomParticipant> Participants { get; set; } = new List<StudyRoomParticipant>();
}
