using graduation_project_backend.Models.User;
using BranchEntity = graduation_project_backend.Models.Community.Branch;
using CommunityEntity = graduation_project_backend.Models.Community.Community;

namespace graduation_project_backend.Models.Course;

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid? BranchId { get; set; }
    public CourseLevel Level { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CourseStatus Status { get; set; } = CourseStatus.Draft;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public ApplicationUser Author { get; set; } = null!;
    public CommunityEntity Community { get; set; } = null!;
    public BranchEntity? Branch { get; set; }
    public ICollection<CourseLesson> Lessons { get; set; } = new List<CourseLesson>();
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
}
