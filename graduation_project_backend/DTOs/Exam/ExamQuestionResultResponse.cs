namespace graduation_project_backend.DTOs.Exam;

public sealed class ExamQuestionResultResponse
{
    public Guid QuestionId { get; init; }
    public int DisplayOrder { get; init; }
    public string Text { get; init; } = string.Empty;
    public Guid? ImageMediaId { get; init; }
    public string? TableJson { get; init; }
    public string? Code { get; init; }
    public Guid? SelectedOptionId { get; init; }
    public Guid? CorrectOptionId { get; init; }
    public bool IsCorrect { get; init; }
    public string? Explanation { get; init; }
    public DateTime? AnsweredAtUtc { get; init; }
    public IReadOnlyList<ExamQuestionOptionResponse> Options { get; init; } = [];
}
