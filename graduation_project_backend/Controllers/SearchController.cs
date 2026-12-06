using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Course;
using graduation_project_backend.DTOs.Search;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    private const int MaxQueryLength = 100;

    private readonly ISearchService _searchService;

    public SearchController(ISearchService searchService)
    {
        _searchService = searchService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(GlobalSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchAll(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateSearchParameters(q, page, pageSize, out var trimmedQuery, out var badRequest))
        {
            return badRequest!;
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _searchService.SearchAllAsync(
            trimmedQuery,
            currentUserId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResponse<UserSearchResultResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateSearchParameters(q, page, pageSize, out var trimmedQuery, out var badRequest))
        {
            return badRequest!;
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _searchService.SearchUsersAsync(
            trimmedQuery,
            currentUserId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("posts")]
    [ProducesResponseType(typeof(PagedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchPosts(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? section = null,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateSearchParameters(q, page, pageSize, out var trimmedQuery, out var badRequest))
        {
            return badRequest!;
        }

        if (!TryParseOptionalEnum(section, out PostSection? parsedSection))
        {
            return BadRequest(new { message = "Invalid post section." });
        }

        if (!TryParseOptionalEnum(type, out PostType? parsedType))
        {
            return BadRequest(new { message = "Invalid post type." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _searchService.SearchPostsAsync(
            trimmedQuery,
            currentUserId,
            page,
            pageSize,
            parsedSection,
            parsedType,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("communities")]
    [ProducesResponseType(typeof(CommunitySearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchCommunities(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateSearchParameters(q, page, pageSize, out var trimmedQuery, out var badRequest))
        {
            return badRequest!;
        }

        var result = await _searchService.SearchCommunitiesAsync(
            trimmedQuery,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("courses")]
    [ProducesResponseType(typeof(PagedResponse<CourseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchCourses(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateSearchParameters(q, page, pageSize, out var trimmedQuery, out var badRequest))
        {
            return badRequest!;
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _searchService.SearchCoursesAsync(
            trimmedQuery,
            currentUserId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    private bool TryValidateSearchParameters(
        string? query,
        int page,
        int pageSize,
        out string trimmedQuery,
        out IActionResult? badRequest)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            trimmedQuery = string.Empty;
            badRequest = BadRequest(new { message = "Search query 'q' cannot be empty." });
            return false;
        }

        trimmedQuery = query.Trim();
        if (trimmedQuery.Length > MaxQueryLength)
        {
            badRequest = BadRequest(new { message = $"Search query 'q' cannot exceed {MaxQueryLength} characters." });
            return false;
        }

        if (page < 1 || pageSize < 1)
        {
            badRequest = BadRequest(new { message = "page and pageSize must be at least 1." });
            return false;
        }

        badRequest = null;
        return true;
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
