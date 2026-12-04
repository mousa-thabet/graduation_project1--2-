namespace graduation_project_backend.DTOs.Course;

public sealed class CourseEnrollmentResponse
{
    public Guid EnrollmentId { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public DateTime EnrolledAtUtc { get; init; }
}
