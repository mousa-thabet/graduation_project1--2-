using graduation_project_backend.Models.Course;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class CourseLessonProgressConfiguration : IEntityTypeConfiguration<CourseLessonProgress>
{
    public void Configure(EntityTypeBuilder<CourseLessonProgress> builder)
    {
        builder.HasKey(progress => new { progress.CourseEnrollmentId, progress.CourseLessonId });

        builder.Property(progress => progress.CompletedAtUtc)
            .IsRequired();

        builder.HasIndex(progress => progress.CourseLessonId);

        builder.HasOne(progress => progress.CourseEnrollment)
            .WithMany(enrollment => enrollment.ProgressEntries)
            .HasForeignKey(progress => progress.CourseEnrollmentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(progress => progress.CourseLesson)
            .WithMany(lesson => lesson.ProgressEntries)
            .HasForeignKey(progress => progress.CourseLessonId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
