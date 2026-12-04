namespace graduation_project_backend.DTOs.Course;

public sealed class MyCourseEnrollmentResponse
{
    public Guid EnrollmentId { get; init; }
    public Guid CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Level { get; init; } = string.Empty;
    public Guid CommunityId { get; init; }
    public string CommunityNameAr { get; init; } = string.Empty;
    public string CommunityNameEn { get; init; } = string.Empty;
    public Guid? BranchId { get; init; }
    public string? BranchNameAr { get; init; }
    public string? BranchNameEn { get; init; }
    public DateTime EnrolledAtUtc { get; init; }
    public int TotalLessonsCount { get; init; }
    public int CompletedLessonsCount { get; init; }
    public decimal CompletionPercentage { get; init; }
    public bool IsCompleted { get; init; }
}
