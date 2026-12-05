using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/exams")]
public sealed class ExamsController : ControllerBase
{
    private readonly IExamService _examService;

    public ExamsController(IExamService examService)
    {
        _examService = examService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ExamSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ExamSummaryResponse>>> GetExams(
        [FromQuery] string? communityId,
        [FromQuery] string? branchId,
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

        var exams = await _examService.GetExamsAsync(
            parsedCommunityId,
            parsedBranchId,
            search,
            cancellationToken);

        return Ok(exams);
    }

    [HttpGet("{examId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ExamDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamDetailResponse>> GetExamById(
        string examId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(examId, out var parsedExamId))
        {
            return BadRequest(new { message = "Invalid exam ID." });
        }

        var exam = await _examService.GetExamByIdAsync(parsedExamId, cancellationToken);
        return exam is null
            ? NotFound(new { message = "Exam not found." })
            : Ok(exam);
    }

    [HttpPost("{examId}/start")]
    [Authorize]
    [ProducesResponseType(typeof(ExamAttemptDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamAttemptDetailResponse>> StartAttempt(
        string examId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(examId, out var parsedExamId))
        {
            return BadRequest(new { message = "Invalid exam ID." });
        }

        var attempt = await _examService.StartAttemptAsync(userId, parsedExamId, cancellationToken);
        return attempt is null
            ? NotFound(new { message = "Exam not found." })
            : StatusCode(StatusCodes.Status201Created, attempt);
    }

    [HttpGet("attempts/my")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MyExamAttemptResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyExamAttemptResponse>>> GetMyAttempts(
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var attempts = await _examService.GetMyAttemptsAsync(userId, cancellationToken);
        return Ok(attempts);
    }

    [HttpGet("attempts/{attemptId}")]
    [Authorize]
    [ProducesResponseType(typeof(ExamAttemptDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamAttemptDetailResponse>> GetAttemptById(
        string attemptId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(attemptId, out var parsedAttemptId))
        {
            return BadRequest(new { message = "Invalid attempt ID." });
        }

        var result = await _examService.GetAttemptByIdAsync(userId, parsedAttemptId, cancellationToken);
        return result.Status switch
        {
            ExamAttemptAccessStatus.Succeeded => Ok(result.Attempt),
            ExamAttemptAccessStatus.NotFound => NotFound(new { message = "Exam attempt not found." }),
            ExamAttemptAccessStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have access to this exam attempt." }),
            _ => BadRequest(new { message = "Unable to retrieve exam attempt." })
        };
    }

    [HttpPost("attempts/{attemptId}/submit")]
    [Authorize]
    [ProducesResponseType(typeof(ExamAttemptResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamAttemptResultResponse>> SubmitAttempt(
        string attemptId,
        [FromBody] SubmitExamAttemptRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(attemptId, out var parsedAttemptId))
        {
            return BadRequest(new { message = "Invalid attempt ID." });
        }

        var result = await _examService.SubmitAttemptAsync(
            userId,
            parsedAttemptId,
            request,
            cancellationToken);

        return result.Status switch
        {
            ExamSubmitStatus.Succeeded => Ok(result.Result),
            ExamSubmitStatus.NotFound => NotFound(new { message = "Exam attempt not found." }),
            ExamSubmitStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have access to this exam attempt." }),
            ExamSubmitStatus.AlreadySubmitted => Conflict(
                new { message = result.ErrorMessage ?? "This exam attempt has already been submitted." }),
            ExamSubmitStatus.Expired => BadRequest(
                new { message = result.ErrorMessage ?? "The exam attempt time limit has expired." }),
            ExamSubmitStatus.InvalidSubmission => BadRequest(
                new { message = result.ErrorMessage ?? "Invalid exam submission." }),
            _ => BadRequest(new { message = "Unable to submit exam attempt." })
        };
    }

    [HttpGet("attempts/{attemptId}/result")]
    [Authorize]
    [ProducesResponseType(typeof(ExamAttemptResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamAttemptResultResponse>> GetAttemptResult(
        string attemptId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(attemptId, out var parsedAttemptId))
        {
            return BadRequest(new { message = "Invalid attempt ID." });
        }

        var result = await _examService.GetAttemptResultAsync(userId, parsedAttemptId, cancellationToken);
        return result.Status switch
        {
            ExamResultReadStatus.Succeeded => Ok(result.Result),
            ExamResultReadStatus.NotFound => NotFound(new { message = "Exam attempt not found." }),
            ExamResultReadStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have access to this exam attempt." }),
            ExamResultReadStatus.NotSubmittedYet => Conflict(
                new { message = "Exam attempt has not been submitted yet." }),
            _ => BadRequest(new { message = "Unable to retrieve exam result." })
        };
    }
}
