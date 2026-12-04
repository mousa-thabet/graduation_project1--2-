using graduation_project_backend.DTOs.Community;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/communities")]
[AllowAnonymous]
public sealed class CommunitiesController : ControllerBase
{
    private readonly ICommunityService _communityService;

    public CommunitiesController(ICommunityService communityService)
    {
        _communityService = communityService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CommunityResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CommunityResponse>>> GetCommunities(
        CancellationToken cancellationToken)
    {
        var communities = await _communityService.GetCommunitiesAsync(cancellationToken);
        return Ok(communities);
    }

    [HttpGet("{communityId}")]
    [ProducesResponseType(typeof(CommunityDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommunityDetailResponse>> GetCommunityById(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!TryParseGuid(communityId, out var parsedCommunityId))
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
    [ProducesResponseType(typeof(IReadOnlyList<BranchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BranchResponse>>> GetBranchesByCommunityId(
        string communityId,
        CancellationToken cancellationToken)
    {
        if (!TryParseGuid(communityId, out var parsedCommunityId))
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
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BranchResponse>> GetBranchById(
        string communityId,
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!TryParseGuid(communityId, out var parsedCommunityId))
        {
            return BadRequest(new { message = "Invalid community ID." });
        }

        if (!TryParseGuid(branchId, out var parsedBranchId))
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

    private static bool TryParseGuid(string value, out Guid id)
    {
        return Guid.TryParse(value, out id) && id != Guid.Empty;
    }
}
