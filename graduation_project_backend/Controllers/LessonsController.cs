using graduation_project_backend.DTOs.Course;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/lessons")]
public sealed class LessonsController : ControllerBase
{
    private readonly ICourseService _courseService;

    public LessonsController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet("{lessonId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CourseLessonResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseLessonResponse>> GetLessonById(
        string lessonId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(lessonId, out var parsedLessonId))
        {
            return BadRequest(new { message = "Invalid lesson ID." });
        }

        var lesson = await _courseService.GetLessonByIdAsync(parsedLessonId, cancellationToken);
        return lesson is null
            ? NotFound(new { message = "Lesson not found." })
            : Ok(lesson);
    }

    [HttpPost("{lessonId}/progress")]
    [Authorize]
    [ProducesResponseType(typeof(LessonProgressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(LessonProgressResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LessonProgressResponse>> RecordLessonProgress(
        string lessonId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(lessonId, out var parsedLessonId))
        {
            return BadRequest(new { message = "Invalid lesson ID." });
        }

        var result = await _courseService.RecordLessonProgressAsync(userId, parsedLessonId, cancellationToken);
        return result.Status switch
        {
            LessonProgressStatus.Created => StatusCode(StatusCodes.Status201Created, result.Progress),
            LessonProgressStatus.AlreadyCompleted => Ok(result.Progress),
            LessonProgressStatus.LessonNotFound => NotFound(new { message = "Lesson not found." }),
            LessonProgressStatus.NotEnrolled => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You must be enrolled in this course to record lesson progress." }),
            _ => BadRequest(new { message = "Unable to record lesson progress." })
        };
    }
}
