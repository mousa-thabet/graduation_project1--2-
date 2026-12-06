using graduation_project_backend.DTOs.Community;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/communities")]
public sealed class CommunitiesController : ControllerBase
{
    private readonly ICommunityService _communityService;
    private readonly IMembershipService _membershipService;

    public CommunitiesController(
        ICommunityService communityService,
        IMembershipService membershipService)
    {
        _communityService = communityService;
        _membershipService = membershipService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CommunityResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CommunityResponse>>> GetCommunities(
        CancellationToken cancellationToken)
    {
        var communities = await _communityService.GetCommunitiesAsync(cancellationToken);
        return Ok(communities);
    }

    [HttpGet("my-memberships")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MyCommunityMembershipResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyCommunityMembershipResponse>>> GetMyMemberships(
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        var memberships = await _membershipService.GetMyCommunityMembershipsAsync(userId, cancellationToken);
        return Ok(memberships);
    }

    [HttpGet("{communityId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CommunityDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommunityDetailResponse>> GetCommunityById(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        var community = await _communityService.GetCommunityByIdAsync(
            parsedCommunityId,
            cancellationToken);

        return community is null
            ? NotFound(new { message = "Community not found." })
            : Ok(community);
    }

    [HttpGet("{communityId}/branches")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<BranchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BranchResponse>>> GetBranchesByCommunityId(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        var branches = await _communityService.GetBranchesByCommunityIdAsync(
            parsedCommunityId,
            cancellationToken);

        return branches is null
            ? NotFound(new { message = "Community not found." })
            : Ok(branches);
    }

    [HttpGet("{communityId}/branches/{branchId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BranchResponse>> GetBranchById(
        string communityId,
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (!ControllerHelpers.TryParseGuid(branchId, out var parsedBranchId))
        {
            return BadRequest(new { message = "Invalid branch ID." });
        }

        var branch = await _communityService.GetBranchByIdAsync(
            parsedCommunityId,
            parsedBranchId,
            cancellationToken);

        return branch is null
            ? NotFound(new { message = "Branch not found." })
            : Ok(branch);
    }

    [HttpPost("{communityId}/join")]
    [Authorize]
    [ProducesResponseType(typeof(CommunityMembershipResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CommunityMembershipResponse>> JoinCommunity(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        var result = await _membershipService.JoinCommunityAsync(userId, parsedCommunityId, cancellationToken);
        return result.Status switch
        {
            MembershipJoinStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Membership),
            MembershipJoinStatus.TargetNotFound => NotFound(new { message = "Community not found." }),
            MembershipJoinStatus.AlreadyMember => Conflict(new { message = "User is already a member of this community." }),
            _ => BadRequest(new { message = "Unable to join community." })
        };
    }

    [HttpDelete("{communityId}/leave")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LeaveCommunity(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        var status = await _membershipService.LeaveCommunityAsync(userId, parsedCommunityId, cancellationToken);
        return status switch
        {
            MembershipLeaveStatus.Succeeded => NoContent(),
            MembershipLeaveStatus.NotMember => NotFound(new { message = "Active community membership was not found." }),
            _ => BadRequest(new { message = "Unable to leave community." })
        };
    }

    [HttpGet("{communityId}/members")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<MembershipMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<MembershipMemberResponse>>> GetCommunityMembers(
        string communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "Page and pageSize must be greater than zero." });
        }

        var members = await _membershipService.GetCommunityMembersAsync(
            parsedCommunityId,
            page,
            pageSize,
            cancellationToken);

        return members is null
            ? NotFound(new { message = "Community not found." })
            : Ok(members);
    }
}
