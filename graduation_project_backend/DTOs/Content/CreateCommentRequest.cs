using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Content;

public sealed class CreateCommentRequest
{
    [Required]
    [MaxLength(200)]
    public string Text { get; init; } = string.Empty;

    public Guid? ParentCommentId { get; init; }

    [MaxLength(200)]
    public string? ReplyToHandle { get; init; }
}
