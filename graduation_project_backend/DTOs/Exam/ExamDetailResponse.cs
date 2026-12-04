namespace graduation_project_backend.DTOs.Exam;

public sealed class ExamDetailResponse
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
    public Guid LatestVersionId { get; init; }
    public int VersionNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public int QuestionCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public IReadOnlyList<ExamQuestionResponse> Questions { get; init; } = [];
}
