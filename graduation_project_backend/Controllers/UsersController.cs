using graduation_project_backend.DTOs.Social;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly ISocialService _socialService;

    public UsersController(ISocialService socialService)
    {
        _socialService = socialService;
    }

    [HttpGet("blocked")]
    [ProducesResponseType(typeof(IReadOnlyList<BlockedUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<BlockedUserResponse>>> GetBlockedUsers(
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var blockedUsers = await _socialService.GetBlockedUsersAsync(currentUserId, cancellationToken);
        return Ok(blockedUsers);
    }

    [HttpPost("{userId}/block")]
    [ProducesResponseType(typeof(BlockedUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockedUserResponse>> BlockUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var result = await _socialService.BlockUserAsync(currentUserId, targetUserId, cancellationToken);
        return result.Status switch
        {
            BlockUserStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Block),
            BlockUserStatus.SelfBlockNotAllowed => BadRequest(new { message = "You cannot block yourself." }),
            BlockUserStatus.TargetUserNotFound => NotFound(new { message = "Target user not found." }),
            BlockUserStatus.AlreadyBlocked => Conflict(new { message = "User is already blocked." }),
            _ => BadRequest(new { message = "Unable to block user." })
        };
    }

    [HttpDelete("{userId}/block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnblockUser(
        string userId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(userId, out var targetUserId))
        {
            return BadRequest(new { message = "Invalid user ID." });
        }

        var status = await _socialService.UnblockUserAsync(currentUserId, targetUserId, cancellationToken);
        return status switch
        {
            UnblockUserStatus.Succeeded => NoContent(),
            UnblockUserStatus.SelfUnblockNotAllowed => BadRequest(new { message = "You cannot unblock yourself." }),
            UnblockUserStatus.BlockNotFound => NotFound(new { message = "Active block for this user was not found." }),
            _ => BadRequest(new { message = "Unable to unblock user." })
        };
    }
}
