using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Media;

public sealed class LibraryItem
{
    public Guid Id { get; set; }
    public Guid? MediaFileId { get; set; }
    public Guid? OwnerUserId { get; set; }
    public LibraryMediaType MediaType { get; set; }
    public LibraryItemSource Source { get; set; }
    public LibraryItemReviewStatus ReviewStatus { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public string? ReviewReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }

    public MediaFile? MediaFile { get; set; }
    public ApplicationUser? OwnerUser { get; set; }
}
