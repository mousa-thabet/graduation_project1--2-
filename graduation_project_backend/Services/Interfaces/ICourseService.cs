using graduation_project_backend.DTOs.Course;
using graduation_project_backend.Models.Course;

namespace graduation_project_backend.Services.Interfaces;

public interface ICourseService
{
    Task<IReadOnlyList<CourseResponse>> GetCoursesAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        CourseLevel? level = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<CourseDetailResponse?> GetCourseByIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseLessonResponse>?> GetLessonsByCourseIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<CourseLessonResponse?> GetLessonByIdAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default);

    Task<EnrollCourseResult> EnrollAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyCourseEnrollmentResponse>> GetMyEnrollmentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<RecordLessonProgressResult> RecordLessonProgressAsync(
        Guid userId,
        Guid lessonId,
        CancellationToken cancellationToken = default);

    Task<CourseProgressResult> GetCourseProgressAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);
}

public enum CourseEnrollmentStatus
{
    Succeeded,
    CourseNotFound,
    AlreadyEnrolled
}

public sealed record EnrollCourseResult(
    CourseEnrollmentStatus Status,
    CourseEnrollmentResponse? Enrollment);

public enum LessonProgressStatus
{
    Created,
    AlreadyCompleted,
    LessonNotFound,
    NotEnrolled
}

public sealed record RecordLessonProgressResult(
    LessonProgressStatus Status,
    LessonProgressResponse? Progress);

public enum CourseProgressStatus
{
    Succeeded,
    CourseNotFound,
    EnrollmentNotFound
}

public sealed record CourseProgressResult(
    CourseProgressStatus Status,
    CourseProgressResponse? Progress);
