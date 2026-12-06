using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Study;

public sealed class CreateStudyRoomMessageRequest
{
    [Required]
    [MaxLength(200)]
    public string Text { get; init; } = string.Empty;
}
