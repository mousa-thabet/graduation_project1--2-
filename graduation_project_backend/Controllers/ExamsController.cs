using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Services;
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
        if (!TryParseOptionalFilters(communityId, branchId, out var parsedCommunityId, out var parsedBranchId, out var error))
        {
            return BadRequest(new { message = error });
        }

        var exams = await _examService.GetExamsAsync(
            parsedCommunityId,
            parsedBranchId,
            search,
            cancellationToken);

        return Ok(exams);
    }

    [HttpGet("my")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(IReadOnlyList<ExamSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ExamSummaryResponse>>> GetMyExams(
        [FromQuery] string? communityId,
        [FromQuery] string? branchId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!TryParseOptionalFilters(communityId, branchId, out var parsedCommunityId, out var parsedBranchId, out var error))
        {
            return BadRequest(new { message = error });
        }

        var exams = await _examService.GetMyAuthoredExamsAsync(
            userId,
            parsedCommunityId,
            parsedBranchId,
            status,
            search,
            cancellationToken);

        return Ok(exams);
    }

    [HttpGet("manage")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(IReadOnlyList<ExamSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ExamSummaryResponse>>> GetAllExamsForAdmin(
        [FromQuery] string? communityId,
        [FromQuery] string? branchId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (!TryParseOptionalFilters(communityId, branchId, out var parsedCommunityId, out var parsedBranchId, out var error))
        {
            return BadRequest(new { message = error });
        }

        var exams = await _examService.GetAllExamsForAdminAsync(
            parsedCommunityId,
            parsedBranchId,
            status,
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

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var isAdmin = User.IsInRole(IdentityRoleInitializer.AdminRole);

        var exam = await _examService.GetExamByIdAsync(parsedExamId, currentUserId, isAdmin, cancellationToken);
        return exam is null
            ? NotFound(new { message = "Exam not found." })
            : Ok(exam);
    }

    [HttpGet("{examId}/manage")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorExamDetailResponse>> GetExamForAuthoring(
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

        var result = await _examService.GetExamForAuthoringAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => Ok(result.Exam),
            ExamAuthoringStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Exam not found." }),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to manage this exam." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to load exam." })
        };
    }

    [HttpPost]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthorExamDetailResponse>> CreateExam(
        [FromBody] SaveExamRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var result = await _examService.CreateExamAsync(
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            request,
            cancellationToken);

        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Exam),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to create an exam." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid exam creation request." })
        };
    }

    [HttpPut("{examId}")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorExamDetailResponse>> UpdateExam(
        string examId,
        [FromBody] SaveExamRequest request,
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

        var result = await _examService.UpdateExamAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            request,
            cancellationToken);

        return MapAuthoringMutation(result);
    }

    [HttpDelete("{examId}")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteExam(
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

        var status = await _examService.DeleteExamAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return status switch
        {
            ExamDeleteStatus.Succeeded => NoContent(),
            ExamDeleteStatus.NotFound => NotFound(new { message = "Exam not found." }),
            ExamDeleteStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have permission to delete this exam." }),
            _ => BadRequest(new { message = "Unable to delete exam." })
        };
    }

    [HttpPost("{examId}/publish")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorExamDetailResponse>> PublishExam(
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

        var result = await _examService.PublishExamAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return MapAuthoringMutation(result);
    }

    [HttpPost("{examId}/unpublish")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorExamDetailResponse>> UnpublishExam(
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

        var result = await _examService.UnpublishExamAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return MapAuthoringMutation(result);
    }

    [HttpPost("{examId}/questions")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamQuestionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorExamQuestionResponse>> AddQuestion(
        string examId,
        [FromBody] SaveExamQuestionRequest request,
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

        var result = await _examService.AddQuestionAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            request,
            cancellationToken);

        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Question),
            ExamAuthoringStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Exam not found." }),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to modify this exam." }),
            ExamAuthoringStatus.Conflict => Conflict(new { message = result.ErrorMessage }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid question request." })
        };
    }

    [HttpPut("{examId}/questions/{questionId}")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(AuthorExamQuestionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorExamQuestionResponse>> UpdateQuestion(
        string examId,
        string questionId,
        [FromBody] SaveExamQuestionRequest request,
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

        if (!ControllerHelpers.TryParseGuid(questionId, out var parsedQuestionId))
        {
            return BadRequest(new { message = "Invalid question ID." });
        }

        var result = await _examService.UpdateQuestionAsync(
            parsedExamId,
            parsedQuestionId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            request,
            cancellationToken);

        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => Ok(result.Question),
            ExamAuthoringStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Question not found." }),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to modify this exam." }),
            ExamAuthoringStatus.Conflict => Conflict(new { message = result.ErrorMessage }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid question update request." })
        };
    }

    [HttpDelete("{examId}/questions/{questionId}")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteQuestion(
        string examId,
        string questionId,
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

        if (!ControllerHelpers.TryParseGuid(questionId, out var parsedQuestionId))
        {
            return BadRequest(new { message = "Invalid question ID." });
        }

        var status = await _examService.DeleteQuestionAsync(
            parsedExamId,
            parsedQuestionId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return status switch
        {
            ExamQuestionDeleteStatus.Succeeded => NoContent(),
            ExamQuestionDeleteStatus.NotFound => NotFound(new { message = "Question not found." }),
            ExamQuestionDeleteStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have permission to modify this exam." }),
            ExamQuestionDeleteStatus.Conflict => Conflict(
                new { message = "Question cannot be deleted because attempts exist or a published exam must keep at least one question." }),
            _ => BadRequest(new { message = "Unable to delete question." })
        };
    }

    [HttpGet("{examId}/attempts")]
    [Authorize(Policy = "ExamAuthor")]
    [ProducesResponseType(typeof(ExamAttemptsOverviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamAttemptsOverviewResponse>> GetExamAttemptsForAuthor(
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

        var result = await _examService.GetExamAttemptsForAuthorAsync(
            parsedExamId,
            userId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);

        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => Ok(result.Overview),
            ExamAuthoringStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Exam not found." }),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to view these attempts." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to load exam attempts." })
        };
    }

    [HttpGet("attempts/all")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(IReadOnlyList<ExamAuthorAttemptItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ExamAuthorAttemptItemResponse>>> GetAllAttemptsForAdmin(
        [FromQuery] string? examId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        Guid? parsedExamId = null;
        if (!string.IsNullOrWhiteSpace(examId))
        {
            if (!ControllerHelpers.TryParseGuid(examId, out var id))
            {
                return BadRequest(new { message = "Invalid exam ID." });
            }

            parsedExamId = id;
        }

        var attempts = await _examService.GetAllAttemptsForAdminAsync(parsedExamId, search, cancellationToken);
        return Ok(attempts);
    }

    [HttpPost("{examId}/start")]
    [Authorize]
    [ProducesResponseType(typeof(ExamAttemptDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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

        var result = await _examService.StartExamAttemptAsync(userId, parsedExamId, cancellationToken);
        return result.Status switch
        {
            ExamStartStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Attempt),
            ExamStartStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Exam not found." }),
            ExamStartStatus.NotStartedYet => Conflict(new { message = result.ErrorMessage }),
            ExamStartStatus.ScheduleEnded => Conflict(new { message = result.ErrorMessage }),
            ExamStartStatus.MaxAttemptsReached => Conflict(new { message = result.ErrorMessage }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to start exam attempt." })
        };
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

        var result = await _examService.GetAttemptByIdAsync(
            userId,
            parsedAttemptId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);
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

        var result = await _examService.GetAttemptResultAsync(
            userId,
            parsedAttemptId,
            User.IsInRole(IdentityRoleInitializer.AdminRole),
            cancellationToken);
        return result.Status switch
        {
            ExamResultReadStatus.Succeeded => Ok(result.Result),
            ExamResultReadStatus.NotFound => NotFound(new { message = "Exam attempt not found." }),
            ExamResultReadStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have access to this exam attempt." }),
            ExamResultReadStatus.ResultsHidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "Exam results are not available yet." }),
            ExamResultReadStatus.NotSubmittedYet => Conflict(
                new { message = "Exam attempt has not been submitted yet." }),
            _ => BadRequest(new { message = "Unable to retrieve exam result." })
        };
    }

    private ActionResult<AuthorExamDetailResponse> MapAuthoringMutation(ExamAuthoringMutationResult result)
    {
        return result.Status switch
        {
            ExamAuthoringStatus.Succeeded => Ok(result.Exam),
            ExamAuthoringStatus.NotFound => NotFound(new { message = result.ErrorMessage ?? "Exam not found." }),
            ExamAuthoringStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You do not have permission to perform this action." }),
            ExamAuthoringStatus.Conflict => Conflict(new { message = result.ErrorMessage }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid exam request." })
        };
    }

    private static bool TryParseOptionalFilters(
        string? communityId,
        string? branchId,
        out Guid? parsedCommunityId,
        out Guid? parsedBranchId,
        out string? errorMessage)
    {
        parsedCommunityId = null;
        parsedBranchId = null;
        errorMessage = null;

        if (!string.IsNullOrWhiteSpace(communityId))
        {
            if (!ControllerHelpers.TryParseGuid(communityId, out var id))
            {
                errorMessage = "Invalid community ID.";
                return false;
            }

            parsedCommunityId = id;
        }

        if (!string.IsNullOrWhiteSpace(branchId))
        {
            if (!ControllerHelpers.TryParseGuid(branchId, out var id))
            {
                errorMessage = "Invalid branch ID.";
                return false;
            }

            parsedBranchId = id;
        }

        return true;
    }
}
