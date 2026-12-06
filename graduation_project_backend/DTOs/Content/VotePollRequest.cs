using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Content;

public sealed class VotePollRequest
{
    [Required]
    public Guid OptionId { get; init; }
}
