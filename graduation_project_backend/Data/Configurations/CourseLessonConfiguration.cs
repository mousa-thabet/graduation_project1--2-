using graduation_project_backend.Models.Course;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class CourseLessonConfiguration : IEntityTypeConfiguration<CourseLesson>
{
    public void Configure(EntityTypeBuilder<CourseLesson> builder)
    {
        builder.HasKey(lesson => lesson.Id);

        builder.Property(lesson => lesson.Title)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(lesson => lesson.Notes)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(lesson => lesson.VideoName)
            .HasMaxLength(255);

        builder.Property(lesson => lesson.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(lesson => new { lesson.CourseId, lesson.SortOrder })
            .IsUnique();

        builder.HasIndex(lesson => lesson.CourseId);

        builder.HasOne(lesson => lesson.Course)
            .WithMany(course => course.Lessons)
            .HasForeignKey(lesson => lesson.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_CourseLessons_DurationMinutes",
            "[DurationMinutes] BETWEEN 1 AND 600"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_CourseLessons_SortOrder",
            "[SortOrder] >= 0"));

    }
}
