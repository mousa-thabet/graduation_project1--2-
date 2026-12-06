using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly ICommunityService _communityService;
    private readonly IMembershipService _membershipService;

    public BranchesController(
        ICommunityService communityService,
        IMembershipService membershipService)
    {
        _communityService = communityService;
        _membershipService = membershipService;
    }

    [HttpGet("my-memberships")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MyBranchMembershipResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyBranchMembershipResponse>>> GetMyMemberships(
        [FromQuery] string? communityId = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        Guid? parsedCommunityId = null;
        if (!string.IsNullOrWhiteSpace(communityId))
        {
            if (!ControllerHelpers.TryParseGuid(communityId, out var id))
            {
                return BadRequest(new { message = "Invalid community ID." });
            }

            parsedCommunityId = id;
        }

        var memberships = await _membershipService.GetMyBranchMembershipsAsync(
            userId,
            parsedCommunityId,
            cancellationToken);

        return Ok(memberships);
    }

    [HttpGet("{branchId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BranchResponse>> GetBranchById(
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        var branch = await _communityService.GetBranchByIdAsync(
            parsedBranchId,
            cancellationToken);

        return branch is null
            ? NotFound(new { message = "Branch not found." })
            : Ok(branch);
    }

    [HttpPost("{branchId}/join")]
    [Authorize]
    [ProducesResponseType(typeof(BranchMembershipResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BranchMembershipResponse>> JoinBranch(
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        var result = await _membershipService.JoinBranchAsync(userId, parsedBranchId, cancellationToken);
        return result.Status switch
        {
            MembershipJoinStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Membership),
            MembershipJoinStatus.TargetNotFound => NotFound(new { message = "Branch not found." }),
            MembershipJoinStatus.AlreadyMember => Conflict(new { message = "User is already a member of this branch." }),
            _ => BadRequest(new { message = "Unable to join branch." })
        };
    }

    [HttpDelete("{branchId}/leave")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LeaveBranch(
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        var status = await _membershipService.LeaveBranchAsync(userId, parsedBranchId, cancellationToken);
        return status switch
        {
            MembershipLeaveStatus.Succeeded => NoContent(),
            MembershipLeaveStatus.NotMember => NotFound(new { message = "Active branch membership was not found." }),
            _ => BadRequest(new { message = "Unable to leave branch." })
        };
    }

    [HttpGet("{branchId}/members")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<MembershipMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<MembershipMemberResponse>>> GetBranchMembers(
        string branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        var members = await _membershipService.GetBranchMembersAsync(
            parsedBranchId,
            page,
            pageSize,
            cancellationToken);

        return members is null
            ? NotFound(new { message = "Branch not found." })
            : Ok(members);
    }
}
