namespace graduation_project_backend.DTOs.Exam;

public sealed class AuthorExamDetailResponse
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
    public Guid? CourseId { get; init; }
    public string? CourseTitle { get; init; }
    public string Status { get; init; } = "Draft";
    public Guid LatestVersionId { get; init; }
    public int VersionNumber { get; init; }
    public bool LatestVersionHasAttempts { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public int TotalPoints { get; init; }
    public int? PassingScore { get; init; }
    public int? MaxAttempts { get; init; }
    public DateTime? StartsAtUtc { get; init; }
    public DateTime? EndsAtUtc { get; init; }
    public bool ShowResultsImmediately { get; init; }
    public bool ShowCorrectAnswers { get; init; }
    public int QuestionCount { get; init; }
    public int AttemptCount { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public DateTime? PublishedAtUtc { get; init; }
    public IReadOnlyList<AuthorExamQuestionResponse> Questions { get; init; } = [];
}

public sealed class AuthorExamQuestionResponse
{
    public Guid Id { get; init; }
    public int DisplayOrder { get; init; }
    public string Type { get; init; } = "MultipleChoice";
    public int Points { get; init; } = 1;
    public string Text { get; init; } = string.Empty;
    public Guid? ImageMediaId { get; init; }
    public string? TableJson { get; init; }
    public string? Code { get; init; }
    public string? Explanation { get; init; }
    public Guid? CorrectOptionId { get; init; }
    public IReadOnlyList<string> AcceptedAnswers { get; init; } = [];
    public bool IsCaseSensitive { get; init; }
    public IReadOnlyList<AuthorExamQuestionOptionResponse> Options { get; init; } = [];
}

public sealed class AuthorExamQuestionOptionResponse
{
    public Guid Id { get; init; }
    public int DisplayOrder { get; init; }
    public string Text { get; init; } = string.Empty;
    public bool IsCorrect { get; init; }
}

public sealed class ExamAttemptsOverviewResponse
{
    public Guid ExamId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = "Draft";
    public int TotalPoints { get; init; }
    public int? PassingScore { get; init; }
    public int TotalAttempts { get; init; }
    public int SubmittedAttempts { get; init; }
    public int InProgressAttempts { get; init; }
    public decimal AverageScore { get; init; }
    public decimal AveragePercentage { get; init; }
    public decimal? PassRate { get; init; }
    public IReadOnlyList<ExamQuestionStatisticResponse> QuestionStats { get; init; } = [];
    public IReadOnlyList<ExamAuthorAttemptItemResponse> Attempts { get; init; } = [];
}

public sealed class ExamQuestionStatisticResponse
{
    public Guid QuestionId { get; init; }
    public int DisplayOrder { get; init; }
    public string Text { get; init; } = string.Empty;
    public string Type { get; init; } = "MultipleChoice";
    public int Points { get; init; }
    public int AnsweredCount { get; init; }
    public int CorrectCount { get; init; }
    public decimal CorrectRate { get; init; }
}

public sealed class ExamAuthorAttemptItemResponse
{
    public Guid AttemptId { get; init; }
    public Guid ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public Guid ExamVersionId { get; init; }
    public int VersionNumber { get; init; }
    public Guid StudentId { get; init; }
    public string StudentUserName { get; init; } = string.Empty;
    public string StudentDisplayName { get; init; } = string.Empty;
    public DateTime StartedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public bool IsSubmitted { get; init; }
    public bool IsExpired { get; init; }
    public int? Score { get; init; }
    public int MaxScore { get; init; }
    public int? PassingScore { get; init; }
    public int TotalQuestions { get; init; }
    public decimal? Percentage { get; init; }
    public bool? Passed { get; init; }
}
