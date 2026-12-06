using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.User;

public sealed class UpdateMyProfileRequest
{
    [Required]
    [MaxLength(200)]
    public string DisplayName { get; init; } = string.Empty;

    public Guid? AvatarMediaId { get; init; }
}
