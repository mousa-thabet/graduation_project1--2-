using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace graduation_project_backend.DTOs.Media;

public sealed class UploadMediaRequest
{
    [Required]
    public IFormFile File { get; init; } = null!;

    public string Purpose { get; init; } = "General";

    public string? Visibility { get; init; }

    [Range(1, 86400)]
    public int? DurationSeconds { get; init; }
}
