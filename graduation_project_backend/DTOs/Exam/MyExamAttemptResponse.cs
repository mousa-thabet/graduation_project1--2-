namespace graduation_project_backend.DTOs.Exam;

public sealed class MyExamAttemptResponse
{
    public Guid AttemptId { get; init; }
    public Guid ExamId { get; init; }
    public Guid ExamVersionId { get; init; }
    public int VersionNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid CommunityId { get; init; }
    public Guid? BranchId { get; init; }
    public int DurationMinutes { get; init; }
    public DateTime StartedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public bool IsSubmitted { get; init; }
    public bool IsExpired { get; init; }
    public int? Score { get; init; }
    public int TotalQuestions { get; init; }
    public decimal? Percentage { get; init; }
}
