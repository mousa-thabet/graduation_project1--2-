namespace graduation_project_backend.DTOs.Course;

public sealed class CourseLessonProgressItemResponse
{
    public Guid LessonId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int SortOrder { get; init; }
    public int DurationMinutes { get; init; }
    public bool IsCompleted { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
}
