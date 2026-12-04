using graduation_project_backend.DTOs.Community;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/branches")]
[AllowAnonymous]
public sealed class BranchesController : ControllerBase
{
    private readonly ICommunityService _communityService;

    public BranchesController(ICommunityService communityService)
    {
        _communityService = communityService;
    }

    [HttpGet("{branchId}")]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BranchResponse>> GetBranchById(
        string branchId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(branchId, out var parsedBranchId) || parsedBranchId == Guid.Empty)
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
}
