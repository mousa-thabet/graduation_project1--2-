using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.User;

public sealed class UpdateStudyProfileRequest
{
    [MaxLength(2000)]
    public string? Bio { get; init; }

    [MaxLength(200)]
    public string? University { get; init; }

    [MaxLength(200)]
    public string? Location { get; init; }

    [MaxLength(500)]
    public string? Website { get; init; }

    public Guid? CoverMediaId { get; init; }
    public Guid? PinnedPostId { get; init; }
}
