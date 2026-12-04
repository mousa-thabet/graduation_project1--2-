namespace graduation_project_backend.DTOs.Exam;

public sealed class ExamQuestionOptionResponse
{
    public Guid Id { get; init; }
    public int DisplayOrder { get; init; }
    public string Text { get; init; } = string.Empty;
}
