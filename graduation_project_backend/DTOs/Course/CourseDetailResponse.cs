namespace graduation_project_backend.DTOs.Course;

public sealed class CourseDetailResponse
{
    public Guid Id { get; init; }
    public Guid AuthorId { get; init; }
    public string AuthorDisplayName { get; init; } = string.Empty;
    public string AuthorUserName { get; init; } = string.Empty;
    public Guid CommunityId { get; init; }
    public string CommunityNameAr { get; init; } = string.Empty;
    public string CommunityNameEn { get; init; } = string.Empty;
    public Guid? BranchId { get; init; }
    public string? BranchNameAr { get; init; }
    public string? BranchNameEn { get; init; }
    public string Level { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int LessonCount { get; init; }
    public int TotalDurationMinutes { get; init; }
    public int EnrollmentCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public DateTime? PublishedAtUtc { get; init; }
    public IReadOnlyList<CourseLessonResponse> Lessons { get; init; } = [];
}
