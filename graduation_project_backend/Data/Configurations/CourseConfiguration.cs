using graduation_project_backend.Models.Course;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace graduation_project_backend.Data.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.HasKey(course => course.Id);

        builder.Property(course => course.Level)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(course => course.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(course => course.Title)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(course => course.Description)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(course => course.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(course => new { course.CommunityId, course.Status, course.CreatedAtUtc });
        builder.HasIndex(course => new { course.AuthorId, course.Status });
        builder.HasIndex(course => new { course.BranchId, course.Status });
        builder.HasIndex(course => course.CreatedAtUtc);

        builder.HasOne(course => course.Author)
            .WithMany()
            .HasForeignKey(course => course.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(course => course.Community)
            .WithMany()
            .HasForeignKey(course => course.CommunityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(course => course.Branch)
            .WithMany()
            .HasForeignKey(course => new { course.CommunityId, course.BranchId })
            .HasPrincipalKey(branch => new { branch.CommunityId, branch.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Courses_Level",
            "[Level] IN ('Beginner', 'Intermediate', 'Advanced')"));

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Courses_Status",
            "[Status] IN ('Draft', 'Published')"));
    }
}
