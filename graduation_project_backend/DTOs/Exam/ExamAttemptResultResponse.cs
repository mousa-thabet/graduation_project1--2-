namespace graduation_project_backend.DTOs.Exam;

public sealed class ExamAttemptResultResponse
{
    public Guid AttemptId { get; init; }
    public Guid ExamId { get; init; }
    public Guid ExamVersionId { get; init; }
    public int VersionNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public DateTime StartedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime SubmittedAtUtc { get; init; }
    public int Score { get; init; }
    public int MaxScore { get; init; }
    public int? PassingScore { get; init; }
    public bool? Passed { get; init; }
    public bool ResultsVisible { get; init; } = true;
    public bool CorrectAnswersVisible { get; init; } = true;
    public int TotalQuestions { get; init; }
    public decimal Percentage { get; init; }
    public IReadOnlyList<ExamQuestionResultResponse> Questions { get; init; } = [];
}
