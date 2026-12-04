namespace graduation_project_backend.Models.Course;

public sealed class CourseLessonProgress
{
    public Guid CourseEnrollmentId { get; set; }
    public Guid CourseLessonId { get; set; }
    public DateTime CompletedAtUtc { get; set; }

    public CourseEnrollment CourseEnrollment { get; set; } = null!;
    public CourseLesson CourseLesson { get; set; } = null!;
}
