using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Study;

public sealed class StudySession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public StudySessionStatus Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public DateTime? LastHeartbeatAtUtc { get; set; }
    /// <summary>
    /// The time-zone identifier captured when the session starts. Historical statistics must use this value,
    /// even if the user's time zone changes later.
    /// </summary>
    public string TimeZoneId { get; set; } = string.Empty;
    public string? Goal { get; set; }
    public Guid? TaskId { get; set; }
    public string? SceneId { get; set; }
    public bool RepeatPlan { get; set; }
    // Historical snapshot of the complete plan, including future segments and their sounds, captured when the session starts.
    public string PlanSegmentsJson { get; set; } = "[]";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<StudySessionSegment> Segments { get; set; } = new List<StudySessionSegment>();
    public ICollection<StudySessionMediaSnapshot> MediaSnapshots { get; set; } = new List<StudySessionMediaSnapshot>();
}
