using System.ComponentModel.DataAnnotations;

namespace graduation_project_backend.DTOs.Study;

public sealed class CreateStudyRoomRequest
{
    [Required]
    [MaxLength(80)]
    public string Title { get; init; } = string.Empty;

    [Range(25, 90)]
    public int FocusMinutes { get; init; } = 25;

    [Range(5, 15)]
    public int BreakMinutes { get; init; } = 5;

    public bool IsRecorded { get; init; }
    public bool IsCameraEnabled { get; init; }
    public bool IsMicrophoneEnabled { get; init; }
}
