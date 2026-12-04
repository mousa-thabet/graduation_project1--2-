using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Course;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class CourseService : ICourseService
{
    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Course, bool>> ActivePublishedCourseFilter =
        course => course.Status == CourseStatus.Published
            && course.DeletedAtUtc == null
            && course.Community.IsActive
            && (course.BranchId == null || course.Branch!.IsActive);

    private static readonly Expression<Func<Course, CourseResponse>> CourseSelector =
        course => new CourseResponse
        {
            Id = course.Id,
            AuthorId = course.AuthorId,
            AuthorDisplayName = course.Author.DisplayName,
            AuthorUserName = course.Author.UserName ?? string.Empty,
            CommunityId = course.CommunityId,
            CommunityNameAr = course.Community.NameAr,
            CommunityNameEn = course.Community.NameEn,
            BranchId = course.BranchId,
            BranchNameAr = course.Branch != null ? course.Branch.NameAr : null,
            BranchNameEn = course.Branch != null ? course.Branch.NameEn : null,
            Level = course.Level.ToString(),
            Title = course.Title,
            Description = course.Description,
            Status = course.Status.ToString(),
            LessonCount = course.Lessons.Count(),
            TotalDurationMinutes = course.Lessons.Sum(lesson => (int?)lesson.DurationMinutes) ?? 0,
            EnrollmentCount = course.Enrollments.Count(enrollment => enrollment.LeftAtUtc == null),
            CreatedAtUtc = course.CreatedAtUtc,
            UpdatedAtUtc = course.UpdatedAtUtc,
            PublishedAtUtc = course.PublishedAtUtc
        };

    private static readonly Expression<Func<CourseLesson, CourseLessonResponse>> LessonSelector =
        lesson => new CourseLessonResponse
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            Title = lesson.Title,
            DurationMinutes = lesson.DurationMinutes,
            Notes = lesson.Notes,
            VideoMediaId = lesson.VideoMediaId,
            VideoName = lesson.VideoName,
            SortOrder = lesson.SortOrder,
            CreatedAtUtc = lesson.CreatedAtUtc,
            UpdatedAtUtc = lesson.UpdatedAtUtc
        };

    public CourseService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CourseResponse>> GetCoursesAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        CourseLevel? level = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Course> query = _dbContext.Courses
            .AsNoTracking()
            .Where(ActivePublishedCourseFilter);

        if (communityId.HasValue)
        {
            query = query.Where(course => course.CommunityId == communityId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(course => course.BranchId == branchId.Value);
        }

        if (level.HasValue)
        {
            query = query.Where(course => course.Level == level.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(course =>
                course.Title.Contains(term) ||
                course.Description.Contains(term));
        }

        return await query
            .OrderByDescending(course => course.PublishedAtUtc ?? course.CreatedAtUtc)
            .ThenByDescending(course => course.CreatedAtUtc)
            .Select(CourseSelector)
            .ToListAsync(cancellationToken);
    }

    public async Task<CourseDetailResponse?> GetCourseByIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await _dbContext.Courses
            .AsNoTracking()
            .Where(ActivePublishedCourseFilter)
            .Where(item => item.Id == courseId)
            .Select(CourseSelector)
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return null;
        }

        var lessons = await _dbContext.CourseLessons
            .AsNoTracking()
            .Where(lesson => lesson.CourseId == courseId)
            .OrderBy(lesson => lesson.SortOrder)
            .Select(LessonSelector)
            .ToListAsync(cancellationToken);

        return new CourseDetailResponse
        {
            Id = course.Id,
            AuthorId = course.AuthorId,
            AuthorDisplayName = course.AuthorDisplayName,
            AuthorUserName = course.AuthorUserName,
            CommunityId = course.CommunityId,
            CommunityNameAr = course.CommunityNameAr,
            CommunityNameEn = course.CommunityNameEn,
            BranchId = course.BranchId,
            BranchNameAr = course.BranchNameAr,
            BranchNameEn = course.BranchNameEn,
            Level = course.Level,
            Title = course.Title,
            Description = course.Description,
            Status = course.Status,
            LessonCount = course.LessonCount,
            TotalDurationMinutes = course.TotalDurationMinutes,
            EnrollmentCount = course.EnrollmentCount,
            CreatedAtUtc = course.CreatedAtUtc,
            UpdatedAtUtc = course.UpdatedAtUtc,
            PublishedAtUtc = course.PublishedAtUtc,
            Lessons = lessons
        };
    }

    public async Task<IReadOnlyList<CourseLessonResponse>?> GetLessonsByCourseIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var lessons = await _dbContext.CourseLessons
            .AsNoTracking()
            .Where(lesson => lesson.CourseId == courseId
                && lesson.Course.Status == CourseStatus.Published
                && lesson.Course.DeletedAtUtc == null
                && lesson.Course.Community.IsActive
                && (lesson.Course.BranchId == null || lesson.Course.Branch!.IsActive))
            .OrderBy(lesson => lesson.SortOrder)
            .Select(LessonSelector)
            .ToListAsync(cancellationToken);

        if (lessons.Count > 0)
        {
            return lessons;
        }

        var courseExists = await _dbContext.Courses
            .AsNoTracking()
            .Where(ActivePublishedCourseFilter)
            .AnyAsync(course => course.Id == courseId, cancellationToken);

        return courseExists ? lessons : null;
    }

    public async Task<CourseLessonResponse?> GetLessonByIdAsync(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CourseLessons
            .AsNoTracking()
            .Where(lesson => lesson.Id == lessonId
                && lesson.Course.Status == CourseStatus.Published
                && lesson.Course.DeletedAtUtc == null
                && lesson.Course.Community.IsActive
                && (lesson.Course.BranchId == null || lesson.Course.Branch!.IsActive))
            .Select(LessonSelector)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<EnrollCourseResult> EnrollAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await _dbContext.Courses
            .AsNoTracking()
            .Where(ActivePublishedCourseFilter)
            .Where(item => item.Id == courseId)
            .Select(item => new { item.Id, item.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return new EnrollCourseResult(CourseEnrollmentStatus.CourseNotFound, null);
        }

        var alreadyEnrolled = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .AnyAsync(
                enrollment => enrollment.UserId == userId
                    && enrollment.CourseId == courseId
                    && enrollment.LeftAtUtc == null,
                cancellationToken);

        if (alreadyEnrolled)
        {
            return new EnrollCourseResult(CourseEnrollmentStatus.AlreadyEnrolled, null);
        }

        var enrollment = new CourseEnrollment
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            UserId = userId,
            EnrolledAtUtc = DateTime.UtcNow
        };

        _dbContext.CourseEnrollments.Add(enrollment);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(enrollment).State = EntityState.Detached;

            var duplicateExists = await _dbContext.CourseEnrollments
                .AsNoTracking()
                .AnyAsync(
                    existing => existing.UserId == userId
                        && existing.CourseId == courseId
                        && existing.LeftAtUtc == null,
                    cancellationToken);

            if (duplicateExists)
            {
                return new EnrollCourseResult(CourseEnrollmentStatus.AlreadyEnrolled, null);
            }

            throw;
        }

        return new EnrollCourseResult(
            CourseEnrollmentStatus.Succeeded,
            new CourseEnrollmentResponse
            {
                EnrollmentId = enrollment.Id,
                CourseId = course.Id,
                CourseTitle = course.Title,
                EnrolledAtUtc = enrollment.EnrolledAtUtc
            });
    }

    public async Task<IReadOnlyList<MyCourseEnrollmentResponse>> GetMyEnrollmentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId
                && enrollment.LeftAtUtc == null
                && enrollment.Course.Status == CourseStatus.Published
                && enrollment.Course.DeletedAtUtc == null
                && enrollment.Course.Community.IsActive
                && (enrollment.Course.BranchId == null || enrollment.Course.Branch!.IsActive))
            .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
            .Select(enrollment => new
            {
                EnrollmentId = enrollment.Id,
                CourseId = enrollment.CourseId,
                Title = enrollment.Course.Title,
                Description = enrollment.Course.Description,
                Level = enrollment.Course.Level.ToString(),
                CommunityId = enrollment.Course.CommunityId,
                CommunityNameAr = enrollment.Course.Community.NameAr,
                CommunityNameEn = enrollment.Course.Community.NameEn,
                BranchId = enrollment.Course.BranchId,
                BranchNameAr = enrollment.Course.Branch != null ? enrollment.Course.Branch.NameAr : null,
                BranchNameEn = enrollment.Course.Branch != null ? enrollment.Course.Branch.NameEn : null,
                EnrolledAtUtc = enrollment.EnrolledAtUtc,
                TotalLessonsCount = enrollment.Course.Lessons.Count(),
                CompletedLessonsCount = enrollment.ProgressEntries
                    .Count(progress => progress.CourseLesson.CourseId == enrollment.CourseId)
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row =>
        {
            var (completedCount, percentage, isCompleted) =
                CalculateCompletion(row.CompletedLessonsCount, row.TotalLessonsCount);

            return new MyCourseEnrollmentResponse
            {
                EnrollmentId = row.EnrollmentId,
                CourseId = row.CourseId,
                Title = row.Title,
                Description = row.Description,
                Level = row.Level,
                CommunityId = row.CommunityId,
                CommunityNameAr = row.CommunityNameAr,
                CommunityNameEn = row.CommunityNameEn,
                BranchId = row.BranchId,
                BranchNameAr = row.BranchNameAr,
                BranchNameEn = row.BranchNameEn,
                EnrolledAtUtc = row.EnrolledAtUtc,
                TotalLessonsCount = row.TotalLessonsCount,
                CompletedLessonsCount = completedCount,
                CompletionPercentage = percentage,
                IsCompleted = isCompleted
            };
        }).ToList();
    }

    public async Task<RecordLessonProgressResult> RecordLessonProgressAsync(
        Guid userId,
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var lesson = await _dbContext.CourseLessons
            .AsNoTracking()
            .Where(item => item.Id == lessonId
                && item.Course.Status == CourseStatus.Published
                && item.Course.DeletedAtUtc == null
                && item.Course.Community.IsActive
                && (item.Course.BranchId == null || item.Course.Branch!.IsActive))
            .Select(item => new { item.Id, item.CourseId })
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
        {
            return new RecordLessonProgressResult(LessonProgressStatus.LessonNotFound, null);
        }

        var enrollmentId = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId
                && enrollment.CourseId == lesson.CourseId
                && enrollment.LeftAtUtc == null)
            .Select(enrollment => (Guid?)enrollment.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!enrollmentId.HasValue)
        {
            return new RecordLessonProgressResult(LessonProgressStatus.NotEnrolled, null);
        }

        var existingProgress = await _dbContext.CourseLessonProgress
            .AsNoTracking()
            .Where(progress => progress.CourseEnrollmentId == enrollmentId.Value
                && progress.CourseLessonId == lesson.Id)
            .Select(progress => new { progress.CompletedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        var status = LessonProgressStatus.AlreadyCompleted;
        DateTime completedAtUtc;

        if (existingProgress is not null)
        {
            completedAtUtc = existingProgress.CompletedAtUtc;
        }
        else
        {
            var newProgress = new CourseLessonProgress
            {
                CourseEnrollmentId = enrollmentId.Value,
                CourseLessonId = lesson.Id,
                CompletedAtUtc = DateTime.UtcNow
            };

            _dbContext.CourseLessonProgress.Add(newProgress);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                status = LessonProgressStatus.Created;
                completedAtUtc = newProgress.CompletedAtUtc;
            }
            catch (DbUpdateException)
            {
                _dbContext.Entry(newProgress).State = EntityState.Detached;

                var concurrentProgress = await _dbContext.CourseLessonProgress
                    .AsNoTracking()
                    .Where(progress => progress.CourseEnrollmentId == enrollmentId.Value
                        && progress.CourseLessonId == lesson.Id)
                    .Select(progress => new { progress.CompletedAtUtc })
                    .FirstOrDefaultAsync(cancellationToken);

                if (concurrentProgress is null)
                {
                    throw;
                }

                status = LessonProgressStatus.AlreadyCompleted;
                completedAtUtc = concurrentProgress.CompletedAtUtc;
            }
        }

        var totalLessonsCount = await _dbContext.CourseLessons
            .AsNoTracking()
            .CountAsync(item => item.CourseId == lesson.CourseId, cancellationToken);

        var rawCompletedCount = await _dbContext.CourseLessonProgress
            .AsNoTracking()
            .CountAsync(
                progress => progress.CourseEnrollmentId == enrollmentId.Value
                    && progress.CourseLesson.CourseId == lesson.CourseId,
                cancellationToken);

        var (completedCount, percentage, isCourseCompleted) =
            CalculateCompletion(rawCompletedCount, totalLessonsCount);

        return new RecordLessonProgressResult(
            status,
            new LessonProgressResponse
            {
                CourseEnrollmentId = enrollmentId.Value,
                CourseId = lesson.CourseId,
                LessonId = lesson.Id,
                IsCompleted = true,
                CompletedAtUtc = completedAtUtc,
                CompletedLessonsCount = completedCount,
                TotalLessonsCount = totalLessonsCount,
                CompletionPercentage = percentage,
                IsCourseCompleted = isCourseCompleted
            });
    }

    public async Task<CourseProgressResult> GetCourseProgressAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await _dbContext.Courses
            .AsNoTracking()
            .Where(ActivePublishedCourseFilter)
            .Where(item => item.Id == courseId)
            .Select(item => new { item.Id, item.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return new CourseProgressResult(CourseProgressStatus.CourseNotFound, null);
        }

        var enrollment = await _dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(item => item.UserId == userId
                && item.CourseId == courseId
                && item.LeftAtUtc == null)
            .Select(item => new { item.Id, item.EnrolledAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (enrollment is null)
        {
            return new CourseProgressResult(CourseProgressStatus.EnrollmentNotFound, null);
        }

        var lessonRows = await _dbContext.CourseLessons
            .AsNoTracking()
            .Where(lesson => lesson.CourseId == courseId)
            .OrderBy(lesson => lesson.SortOrder)
            .Select(lesson => new
            {
                lesson.Id,
                lesson.Title,
                lesson.SortOrder,
                lesson.DurationMinutes,
                CompletedAtUtc = lesson.ProgressEntries
                    .Where(progress => progress.CourseEnrollmentId == enrollment.Id)
                    .Select(progress => (DateTime?)progress.CompletedAtUtc)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var lessons = lessonRows
            .Select(item => new CourseLessonProgressItemResponse
            {
                LessonId = item.Id,
                Title = item.Title,
                SortOrder = item.SortOrder,
                DurationMinutes = item.DurationMinutes,
                IsCompleted = item.CompletedAtUtc.HasValue,
                CompletedAtUtc = item.CompletedAtUtc
            })
            .ToList();

        var totalLessonsCount = lessons.Count;
        var rawCompletedCount = lessons.Count(item => item.IsCompleted);
        var (completedCount, percentage, isCompleted) =
            CalculateCompletion(rawCompletedCount, totalLessonsCount);

        return new CourseProgressResult(
            CourseProgressStatus.Succeeded,
            new CourseProgressResponse
            {
                CourseEnrollmentId = enrollment.Id,
                CourseId = course.Id,
                CourseTitle = course.Title,
                EnrolledAtUtc = enrollment.EnrolledAtUtc,
                TotalLessonsCount = totalLessonsCount,
                CompletedLessonsCount = completedCount,
                CompletionPercentage = percentage,
                IsCompleted = isCompleted,
                Lessons = lessons
            });
    }

    private static (int CompletedCount, decimal CompletionPercentage, bool IsCompleted) CalculateCompletion(
        int rawCompletedCount,
        int totalLessonsCount)
    {
        if (totalLessonsCount <= 0)
        {
            return (0, 0m, false);
        }

        var clampedCompleted = Math.Clamp(rawCompletedCount, 0, totalLessonsCount);
        var percentage = Math.Round((decimal)clampedCompleted * 100m / totalLessonsCount, 2);
        return (clampedCompleted, percentage, clampedCompleted == totalLessonsCount);
    }

}
