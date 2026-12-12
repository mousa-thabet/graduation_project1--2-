using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Exam;

public sealed class SaveExamRequest
{
    [Required]
    public Guid CommunityId { get; init; }

    public Guid? BranchId { get; init; }

    public Guid? CourseId { get; init; }

    [Required]
    [MaxLength(80)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; init; }

    [Range(1, 300)]
    public int DurationMinutes { get; init; } = 15;

    [Range(0, 10000)]
    public int? PassingScore { get; init; }

    [Range(1, 1000)]
    public int? MaxAttempts { get; init; }

    public DateTime? StartsAtUtc { get; init; }

    public DateTime? EndsAtUtc { get; init; }

    public bool ShowResultsImmediately { get; init; } = true;

    public bool ShowCorrectAnswers { get; init; } = true;

    public string? Status { get; init; }

    public IReadOnlyList<SaveExamQuestionRequest>? Questions { get; init; }
}

public sealed class SaveExamQuestionRequest
{
    public string Type { get; init; } = "MultipleChoice";

    [Range(1, 100)]
    public int Points { get; init; } = 1;

    public int? DisplayOrder { get; init; }

    [Required]
    [MaxLength(600)]
    public string Text { get; init; } = string.Empty;

    public Guid? ImageMediaId { get; init; }

    [MaxLength(12000)]
    public string? TableJson { get; init; }

    [MaxLength(12000)]
    public string? Code { get; init; }

    [MaxLength(600)]
    public string? Explanation { get; init; }

    public IReadOnlyList<SaveExamQuestionOptionRequest>? Options { get; init; }

    public IReadOnlyList<string>? AcceptedAnswers { get; init; }

    public bool IsCaseSensitive { get; init; }
}

public sealed class SaveExamQuestionOptionRequest
{
    [Required]
    [MaxLength(200)]
    public string Text { get; init; } = string.Empty;

    public bool IsCorrect { get; init; }
}
