using graduation_project_backend.DTOs.Course;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/courses")]
public sealed class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CourseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetCourses(
        [FromQuery] string? communityId,
        [FromQuery] string? branchId,
        [FromQuery] string? level,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        Guid? parsedCommunityId = null;
        if (!string.IsNullOrWhiteSpace(communityId))
        {
            if (!ControllerHelpers.TryParseGuid(communityId, out var id))
            {
                return BadRequest(new { message = "Invalid community ID." });
            }

            parsedCommunityId = id;
        }

        Guid? parsedBranchId = null;
        if (!string.IsNullOrWhiteSpace(branchId))
        {
            if (!ControllerHelpers.TryParseGuid(branchId, out var id))
            {
                return BadRequest(new { message = "Invalid branch ID." });
            }

            parsedBranchId = id;
        }

        CourseLevel? parsedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (int.TryParse(level, out _) ||
                !Enum.TryParse<CourseLevel>(level.Trim(), ignoreCase: true, out var value) ||
                !Enum.IsDefined(value))
            {
                return BadRequest(new { message = "Invalid course level." });
            }

            parsedLevel = value;
        }

        var courses = await _courseService.GetCoursesAsync(
            parsedCommunityId,
            parsedBranchId,
            parsedLevel,
            search,
            cancellationToken);

        return Ok(courses);
    }

    [HttpGet("my-enrollments")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MyCourseEnrollmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyCourseEnrollmentResponse>>> GetMyEnrollments(
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var enrollments = await _courseService.GetMyEnrollmentsAsync(userId, cancellationToken);
        return Ok(enrollments);
    }

    [HttpGet("{courseId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CourseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailResponse>> GetCourseById(
        string courseId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(courseId, out var parsedCourseId))
        {
            return BadRequest(new { message = "Invalid course ID." });
        }

        var course = await _courseService.GetCourseByIdAsync(parsedCourseId, cancellationToken);
        return course is null
            ? NotFound(new { message = "Course not found." })
            : Ok(course);
    }

    [HttpGet("{courseId}/lessons")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CourseLessonResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CourseLessonResponse>>> GetLessonsByCourseId(
        string courseId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(courseId, out var parsedCourseId))
        {
            return BadRequest(new { message = "Invalid course ID." });
        }

        var lessons = await _courseService.GetLessonsByCourseIdAsync(parsedCourseId, cancellationToken);
        return lessons is null
            ? NotFound(new { message = "Course not found." })
            : Ok(lessons);
    }

    [HttpPost("{courseId}/enroll")]
    [Authorize]
    [ProducesResponseType(typeof(CourseEnrollmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseEnrollmentResponse>> Enroll(
        string courseId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(courseId, out var parsedCourseId))
        {
            return BadRequest(new { message = "Invalid course ID." });
        }

        var result = await _courseService.EnrollAsync(userId, parsedCourseId, cancellationToken);
        return result.Status switch
        {
            CourseEnrollmentStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Enrollment),
            CourseEnrollmentStatus.CourseNotFound => NotFound(new { message = "Course not found." }),
            CourseEnrollmentStatus.AlreadyEnrolled => Conflict(new { message = "User is already enrolled in this course." }),
            _ => BadRequest(new { message = "Unable to complete enrollment." })
        };
    }

    [HttpGet("{courseId}/progress")]
    [Authorize]
    [ProducesResponseType(typeof(CourseProgressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseProgressResponse>> GetCourseProgress(
        string courseId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(courseId, out var parsedCourseId))
        {
            return BadRequest(new { message = "Invalid course ID." });
        }

        var result = await _courseService.GetCourseProgressAsync(userId, parsedCourseId, cancellationToken);
        return result.Status switch
        {
            CourseProgressStatus.Succeeded => Ok(result.Progress),
            CourseProgressStatus.CourseNotFound => NotFound(new { message = "Course not found." }),
            CourseProgressStatus.EnrollmentNotFound => NotFound(new { message = "Active enrollment for this course was not found." }),
            _ => NotFound(new { message = "Course progress not found." })
        };
    }
}
