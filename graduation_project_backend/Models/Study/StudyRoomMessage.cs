using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Study;

public sealed class StudyRoomMessage
{
    public Guid Id { get; set; }
    public Guid StudyRoomId { get; set; }
    public Guid AuthorId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public StudyRoom StudyRoom { get; set; } = null!;
    public ApplicationUser Author { get; set; } = null!;
}
