using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Authorize]
[Route("api/feed")]
public sealed class FeedController : ControllerBase
{
    private readonly IPostService _postService;

    public FeedController(IPostService postService)
    {
        _postService = postService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<PostResponse>>> GetFeed(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? section = null,
        [FromQuery] string? type = null,
        [FromQuery] bool includeOwn = true,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var currentUserId))
        {
            return Unauthorized(new { message = "The authenticated user could not be resolved." });
        }

        if (page < 1 || pageSize < 1)
        {
            return BadRequest(new { message = "page and pageSize must be at least 1." });
        }

        if (!TryParseOptionalEnum(section, out PostSection? parsedSection))
        {
            return BadRequest(new { message = "Invalid post section." });
        }

        if (!TryParseOptionalEnum(type, out PostType? parsedType))
        {
            return BadRequest(new { message = "Invalid post type." });
        }

        var result = await _postService.GetPersonalizedFeedAsync(
            currentUserId,
            page,
            pageSize,
            parsedSection,
            parsedType,
            includeOwn,
            cancellationToken);

        return Ok(result);
    }

    private static bool TryParseOptionalEnum<TEnum>(string? value, out TEnum? parsed)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            parsed = null;
            return true;
        }

        var trimmed = value.Trim();
        if (int.TryParse(trimmed, out _)
            || !Enum.TryParse<TEnum>(trimmed, ignoreCase: true, out var result)
            || !Enum.IsDefined(result))
        {
            parsed = null;
            return false;
        }

        parsed = result;
        return true;
    }
}
