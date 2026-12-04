namespace graduation_project_backend.Models.Study;

public sealed class StudySessionSegment
{
    public Guid Id { get; set; }
    public Guid StudySessionId { get; set; }
    public int Sequence { get; set; }
    public StudySegmentKind Kind { get; set; }
    public int PlannedMinutes { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    // Statistics are derived from Study segments only. Break segments never count as minutes or rounds.
    public int ActualSeconds { get; set; }
    // Completed uses the planned duration; Skipped uses floor(ActualSeconds / 60) and counts as a round only at one minute or more.
    // Interrupted contributes completed actual minutes but never counts as a round. InProgress is excluded from statistics.
    public StudySegmentCompletionState CompletionState { get; set; } = StudySegmentCompletionState.InProgress;
    public string? SoundIdsJson { get; set; } = "[]";
    public DateTime CreatedAtUtc { get; set; }

    public StudySession StudySession { get; set; } = null!;
    public ICollection<StudySessionMediaSnapshot> MediaSnapshots { get; set; } = new List<StudySessionMediaSnapshot>();
}
