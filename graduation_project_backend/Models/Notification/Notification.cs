using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Study;
using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Notification;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public Guid? ActorId { get; set; }
    public NotificationType Type { get; set; }
    public NotificationSection Section { get; set; }
    public string? Title { get; set; }
    public string? I18nKey { get; set; }
    public string? Link { get; set; }
    public Guid? PostId { get; set; }
    public Guid? CommentId { get; set; }
    public Guid? StudyRoomId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }

    public ApplicationUser Recipient { get; set; } = null!;
    public ApplicationUser? Actor { get; set; }
    public Post? Post { get; set; }
    public Comment? Comment { get; set; }
    public StudyRoom? StudyRoom { get; set; }
}
