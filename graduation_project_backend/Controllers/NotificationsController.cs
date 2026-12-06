using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Notification;
using graduation_project_backend.Models.Notification;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<NotificationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? section = null,
        [FromQuery] bool? unreadOnly = null,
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

        if (!TryParseOptionalSection(section, out var parsedSection))
        {
            return BadRequest(new { message = "Invalid notification section." });
        }

        var result = await _notificationService.GetMyNotificationsAsync(
            userId,
            page,
            pageSize,
            parsedSection,
            unreadOnly,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadNotificationCountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        var count = await _notificationService.GetUnreadCountAsync(userId, cancellationToken);
        return Ok(new UnreadNotificationCountResponse { UnreadCount = count });
    }

    [HttpGet("{notificationId}")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNotificationById(
        string notificationId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(notificationId, out var parsedNotificationId))
        {
            return BadRequest(new { message = "Invalid notificationId." });
        }

        var notification = await _notificationService.GetByIdAsync(userId, parsedNotificationId, cancellationToken);
        if (notification is null)
        {
            return NotFound(new { message = "Notification not found." });
        }

        return Ok(notification);
    }

    [HttpPost("{notificationId}/read")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(
        string notificationId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(notificationId, out var parsedNotificationId))
        {
            return BadRequest(new { message = "Invalid notificationId." });
        }

        var notification = await _notificationService.MarkAsReadAsync(userId, parsedNotificationId, cancellationToken);
        if (notification is null)
        {
            return NotFound(new { message = "Notification not found." });
        }

        return Ok(notification);
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(MarkAllNotificationsReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllAsRead(
        [FromQuery] string? section = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!TryParseOptionalSection(section, out var parsedSection))
        {
            return BadRequest(new { message = "Invalid notification section." });
        }

        var result = await _notificationService.MarkAllAsReadAsync(userId, parsedSection, cancellationToken);
        return Ok(result);
    }

    private static bool TryParseOptionalSection(string? value, out NotificationSection? section)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            section = null;
            return true;
        }

        var trimmed = value.Trim();
        if (int.TryParse(trimmed, out _)
            || !Enum.TryParse<NotificationSection>(trimmed, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed))
        {
            section = null;
            return false;
        }

        section = parsed;
        return true;
    }
}
