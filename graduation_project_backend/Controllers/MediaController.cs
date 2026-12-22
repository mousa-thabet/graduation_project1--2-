using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private const long MaxUploadRequestBytes = 65L * 1024 * 1024;
    private readonly IMediaService _mediaService;

    public MediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpPost("upload")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    [ProducesResponseType(typeof(MediaFileResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadMediaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await _mediaService.UploadAsync(
            userId,
            User.IsInRole("Admin"),
            request,
            cancellationToken);

        return result.Status switch
        {
            MediaUploadStatus.Succeeded => CreatedAtAction(
                nameof(GetMetadata),
                new { mediaId = result.Media!.Id },
                result.Media),
            MediaUploadStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You are not allowed to upload this media with the requested settings." }),
            _ => BadRequest(new { message = result.ErrorMessage ?? "Invalid media upload request." })
        };
    }

    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType(typeof(PagedResponse<MediaFileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyMedia(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? purpose = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (page < 1)
        {
            return BadRequest(new { message = "page must be at least 1." });
        }

        if (pageSize < 1)
        {
            return BadRequest(new { message = "pageSize must be at least 1." });
        }

        MediaPurpose? parsedPurpose = null;
        if (!string.IsNullOrWhiteSpace(purpose))
        {
            var trimmed = purpose.Trim();
            if (int.TryParse(trimmed, out _)
                || !Enum.TryParse<MediaPurpose>(trimmed, ignoreCase: true, out var value)
                || !Enum.IsDefined(value))
            {
                return BadRequest(new { message = "Invalid media purpose." });
            }

            parsedPurpose = value;
        }

        var result = await _mediaService.GetMyMediaAsync(
            userId,
            page,
            pageSize,
            parsedPurpose,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{mediaId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MediaFileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMetadata(
        string mediaId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(mediaId, out var parsedMediaId))
        {
            return BadRequest(new { message = "Invalid mediaId." });
        }

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _mediaService.GetMetadataAsync(
            parsedMediaId,
            currentUserId,
            User.IsInRole("Admin"),
            cancellationToken);

        return result.Status switch
        {
            MediaAccessStatus.Succeeded => Ok(result.Media),
            MediaAccessStatus.Unauthorized => Unauthorized(new { message = "Authentication is required to access this media." }),
            MediaAccessStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = "You do not have access to this media." }),
            _ => NotFound(new { message = "Media file not found." })
        };
    }

    [HttpGet("{mediaId}/content")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status206PartialContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status416RangeNotSatisfiable)]
    public async Task<IActionResult> GetContent(
        string mediaId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(mediaId, out var parsedMediaId))
        {
            return BadRequest(new { message = "Invalid mediaId." });
        }

        var rangeHeader = Request.Headers.Range.ToString();
        var ifRangeHeader = Request.Headers.IfRange.ToString();

        Guid? currentUserId = ControllerHelpers.TryGetUserId(User, out var uid) ? uid : null;
        var result = await _mediaService.OpenContentAsync(
            parsedMediaId,
            currentUserId,
            User.IsInRole("Admin"),
            string.IsNullOrWhiteSpace(rangeHeader) ? null : rangeHeader,
            string.IsNullOrWhiteSpace(ifRangeHeader) ? null : ifRangeHeader,
            cancellationToken);

        if (result.Status != MediaAccessStatus.Succeeded ||
            (result.ContentStream is null && result.StatusCode != StatusCodes.Status416RangeNotSatisfiable))
        {
            return result.Status switch
            {
                MediaAccessStatus.Unauthorized => Unauthorized(new { message = "Authentication is required to access this media." }),
                MediaAccessStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = "You do not have access to this media." }),
                _ => NotFound(new { message = "Media file not found." })
            };
        }

        Response.Headers.XContentTypeOptions = "nosniff";

        var hasUpstreamRangeResponse =
            result.StatusCode != StatusCodes.Status200OK
            || !string.IsNullOrWhiteSpace(result.AcceptRanges)
            || !string.IsNullOrWhiteSpace(result.ContentRange)
            || result.ContentLength.HasValue
            || !string.IsNullOrWhiteSpace(result.ETag)
            || result.LastModified.HasValue;

        if (!hasUpstreamRangeResponse && result.ContentStream is not null && result.ContentStream.CanSeek)
        {
            return File(result.ContentStream, result.ContentType!, enableRangeProcessing: true);
        }

        if (!string.IsNullOrWhiteSpace(result.AcceptRanges))
        {
            Response.Headers.AcceptRanges = result.AcceptRanges;
        }

        if (!string.IsNullOrWhiteSpace(result.ContentRange))
        {
            Response.Headers.ContentRange = result.ContentRange;
        }

        if (result.ContentLength.HasValue)
        {
            Response.ContentLength = result.ContentLength.Value;
        }

        if (!string.IsNullOrWhiteSpace(result.ETag))
        {
            Response.Headers.ETag = result.ETag;
        }

        if (result.LastModified.HasValue)
        {
            Response.Headers.LastModified = result.LastModified.Value.ToString("R");
        }

        if (result.StatusCode == StatusCodes.Status416RangeNotSatisfiable)
        {
            return StatusCode(StatusCodes.Status416RangeNotSatisfiable);
        }

        Response.StatusCode = result.StatusCode;
        return File(result.ContentStream!, result.ContentType!);
    }

    [HttpDelete("{mediaId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        string mediaId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryParseGuid(mediaId, out var parsedMediaId))
        {
            return BadRequest(new { message = "Invalid mediaId." });
        }

        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        var status = await _mediaService.DeleteAsync(parsedMediaId, userId, cancellationToken);
        return status switch
        {
            MediaDeleteStatus.Succeeded => NoContent(),
            MediaDeleteStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = "You do not own this media file." }),
            MediaDeleteStatus.InUse => Conflict(new { message = "Media file is currently referenced by an active resource." }),
            _ => NotFound(new { message = "Media file not found." })
        };
    }
}
