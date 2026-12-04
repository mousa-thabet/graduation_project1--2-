using graduation_project_backend.Models.Course;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class CourseEnrollmentConfiguration : IEntityTypeConfiguration<CourseEnrollment>
{
    public void Configure(EntityTypeBuilder<CourseEnrollment> builder)
    {
        builder.HasKey(enrollment => enrollment.Id);

        builder.Property(enrollment => enrollment.EnrolledAtUtc)
            .IsRequired();

        builder.HasIndex(enrollment => new { enrollment.UserId, enrollment.CourseId })
            .IsUnique()
            .HasFilter("[LeftAtUtc] IS NULL");

        builder.HasIndex(enrollment => new { enrollment.CourseId, enrollment.EnrolledAtUtc });
        builder.HasIndex(enrollment => new { enrollment.UserId, enrollment.EnrolledAtUtc });

        builder.HasOne(enrollment => enrollment.Course)
            .WithMany(course => course.Enrollments)
            .HasForeignKey(enrollment => enrollment.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(enrollment => enrollment.User)
            .WithMany()
            .HasForeignKey(enrollment => enrollment.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
