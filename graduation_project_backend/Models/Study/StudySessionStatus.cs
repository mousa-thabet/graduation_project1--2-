namespace graduation_project_backend.Models.Study;

public enum StudySessionStatus
{
    Running = 1,
    Paused = 2,
    // The final segment completed in a non-repeating plan; statistics remain derived from persisted segments.
    Completed = 3,
    // Persisted segments that ended before abandonment remain eligible according to their own completion state.
    Abandoned = 4
}
