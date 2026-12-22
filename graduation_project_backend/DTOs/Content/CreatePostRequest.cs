using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Content;

public sealed class CreatePostRequest
{
    [Required]
    public string Section { get; init; } = string.Empty;

    public string Type { get; init; } = "Post";

    public Guid? CommunityId { get; init; }

    public Guid? BranchId { get; init; }

    [Required]
    [MaxLength(280)]
    public string Text { get; init; } = string.Empty;

    public IReadOnlyList<string>? Tags { get; init; }

    public IReadOnlyList<Guid>? MediaIds { get; init; }

    [Range(1, 1440)]
    public int? AchievementMinutes { get; init; }

    [MaxLength(200)]
    public string? AchievementTask { get; init; }

    [Range(0, 100000)]
    public int? AchievementStreak { get; init; }
}
