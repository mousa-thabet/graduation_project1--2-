namespace graduation_project_backend.DTOs.Exam;

public sealed class ExamQuestionResponse
{
    public Guid Id { get; init; }
    public int DisplayOrder { get; init; }
    public string Type { get; init; } = "MultipleChoice";
    public int Points { get; init; } = 1;
    public bool IsCaseSensitive { get; init; }
    public string Text { get; init; } = string.Empty;
    public Guid? ImageMediaId { get; init; }
    public string? TableJson { get; init; }
    public string? Code { get; init; }
    public IReadOnlyList<ExamQuestionOptionResponse> Options { get; init; } = [];
}
