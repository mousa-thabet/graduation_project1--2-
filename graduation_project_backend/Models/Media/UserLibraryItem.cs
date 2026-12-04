using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Media;

public sealed class UserLibraryItem
{
    public Guid UserId { get; set; }
    public Guid LibraryItemId { get; set; }
    public DateTime AddedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public LibraryItem LibraryItem { get; set; } = null!;
}
