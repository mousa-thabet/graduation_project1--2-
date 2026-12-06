using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Content;

public sealed class UpdateCommentRequest
{
    [Required]
    [MaxLength(200)]
    public string Text { get; init; } = string.Empty;
}
