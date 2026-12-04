namespace graduation_project_backend.DTOs.Course;

public sealed class CourseLessonResponse
{
    public Guid Id { get; init; }
    public Guid CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public string Notes { get; init; } = string.Empty;
    public Guid? VideoMediaId { get; init; }
    public string? VideoName { get; init; }
    public int SortOrder { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
}
