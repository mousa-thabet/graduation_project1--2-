namespace graduation_project_backend.DTOs.Course;

public sealed class CourseProgressResponse
{
    public Guid CourseEnrollmentId { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public DateTime EnrolledAtUtc { get; init; }
    public int TotalLessonsCount { get; init; }
    public int CompletedLessonsCount { get; init; }
    public decimal CompletionPercentage { get; init; }
    public bool IsCompleted { get; init; }
    public IReadOnlyList<CourseLessonProgressItemResponse> Lessons { get; init; } = [];
}
