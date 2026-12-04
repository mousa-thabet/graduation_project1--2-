using graduation_project_backend.Models.User;

namespace graduation_project_backend.Models.Course;

public sealed class CourseEnrollment
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid UserId { get; set; }
    public DateTime EnrolledAtUtc { get; set; }
    public DateTime? LeftAtUtc { get; set; }

    public Course Course { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public ICollection<CourseLessonProgress> ProgressEntries { get; set; } = new List<CourseLessonProgress>();
}
