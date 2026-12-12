using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Exam;

public sealed class SubmitExamAttemptRequest
{
    public IReadOnlyList<SubmitExamAnswerItem> Answers { get; init; } = [];
}

public sealed class SubmitExamAnswerItem
{
    [Required]
    public Guid QuestionId { get; init; }

    public Guid? SelectedOptionId { get; init; }

    public IReadOnlyList<Guid>? SelectedOptionIds { get; init; }

    public string? TextAnswer { get; init; }
}
