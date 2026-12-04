namespace graduation_project_backend.DTOs.Course;

public sealed class LessonProgressResponse
{
    public Guid CourseEnrollmentId { get; init; }
    public Guid CourseId { get; init; }
    public Guid LessonId { get; init; }
    public bool IsCompleted { get; init; }
    public DateTime CompletedAtUtc { get; init; }
    public int CompletedLessonsCount { get; init; }
    public int TotalLessonsCount { get; init; }
    public decimal CompletionPercentage { get; init; }
    public bool IsCourseCompleted { get; init; }
}
