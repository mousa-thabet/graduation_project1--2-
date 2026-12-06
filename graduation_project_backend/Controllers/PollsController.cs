using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/polls")]
public sealed class PollsController : ControllerBase
{
    private readonly IPollService _pollService;

    public PollsController(IPollService pollService)
    {
        _pollService = pollService;
    }

    [HttpGet("{pollId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PollResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PollResponse>> GetPollById(
        string pollId,
        CancellationToken cancellationToken)
    {
        return GetPollAsync(pollId, cancellationToken);
    }

    [HttpGet("{pollId}/results")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PollResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PollResponse>> GetPollResults(
        string pollId,
        CancellationToken cancellationToken)
    {
        return GetPollAsync(pollId, cancellationToken);
    }

    [HttpPost("{pollId}/vote")]
    [Authorize]
    [ProducesResponseType(typeof(PollResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PollResponse>> Vote(
        string pollId,
        VotePollRequest request,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(pollId, out var parsedPollId))
        {
            return BadRequest(new { message = "Invalid poll ID." });
        }

        if (request.OptionId == Guid.Empty)
        {
            return BadRequest(new { message = "Invalid option ID." });
        }

        var result = await _pollService.VoteAsync(userId, parsedPollId, request.OptionId, cancellationToken);
        return result.Status switch
        {
            PollVoteStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Poll),
            PollVoteStatus.PollNotFound => NotFound(new { message = "Poll not found." }),
            PollVoteStatus.OptionNotFound => NotFound(new { message = "Poll option not found in this poll." }),
            PollVoteStatus.AlreadyVoted => Conflict(new { message = "You have already voted in this poll." }),
            _ => BadRequest(new { message = "Unable to submit vote." })
        };
    }

    [HttpDelete("{pollId}/vote")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetractVote(
        string pollId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(pollId, out var parsedPollId))
        {
            return BadRequest(new { message = "Invalid poll ID." });
        }

        var status = await _pollService.RetractVoteAsync(userId, parsedPollId, cancellationToken);
        return status switch
        {
            PollRetractVoteStatus.Succeeded => NoContent(),
            PollRetractVoteStatus.PollNotFound => NotFound(new { message = "Poll not found." }),
            PollRetractVoteStatus.VoteNotFound => NotFound(new { message = "Vote not found for this poll." }),
            _ => BadRequest(new { message = "Unable to remove vote." })
        };
    }

    private async Task<ActionResult<PollResponse>> GetPollAsync(
        string pollId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(pollId, out var parsedPollId))
        {
            return BadRequest(new { message = "Invalid poll ID." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var userId) ? userId : null;
        var poll = await _pollService.GetPollByIdAsync(parsedPollId, currentUserId, cancellationToken);

        return poll is null
            ? NotFound(new { message = "Poll not found." })
            : Ok(poll);
    }
}
