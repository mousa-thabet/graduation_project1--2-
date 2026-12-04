namespace graduation_project_backend.Models.Course;

public sealed class CourseLesson
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? VideoMediaId { get; set; }
    public string? VideoName { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public Course Course { get; set; } = null!;
    public ICollection<CourseLessonProgress> ProgressEntries { get; set; } = new List<CourseLessonProgress>();
}
