using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Study;
using graduation_project_backend.Models.Study;
using graduation_project_backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace graduation_project_backend.Controllers;

[ApiController]
[Authorize]
[Route("api/study-rooms")]
public class StudyRoomsController : ControllerBase
{
    private readonly IStudyRoomService _studyRoomService;

    public StudyRoomsController(IStudyRoomService studyRoomService)
    {
        _studyRoomService = studyRoomService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<StudyRoomSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetRooms(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] bool mineOnly = false,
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

        if (!TryParseOptionalStatus(status, out var parsedStatus))
        {
            return BadRequest(new { message = "Invalid study room status." });
        }

        var result = await _studyRoomService.GetRoomsAsync(
            userId,
            page,
            pageSize,
            parsedStatus,
            mineOnly,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{roomId}")]
    [ProducesResponseType(typeof(StudyRoomDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoomById(
        string roomId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        var room = await _studyRoomService.GetRoomByIdAsync(userId, parsedRoomId, cancellationToken);
        if (room is null)
        {
            return NotFound(new { message = "Study room not found." });
        }

        return Ok(room);
    }

    [HttpPost]
    [ProducesResponseType(typeof(StudyRoomDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateRoom(
        [FromBody] CreateStudyRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await _studyRoomService.CreateRoomAsync(userId, request, cancellationToken);
        if (result.Status != StudyRoomCreateStatus.Succeeded || result.Room is null)
        {
            return BadRequest(new { message = result.ErrorMessage ?? "Invalid study room request." });
        }

        return CreatedAtAction(
            nameof(GetRoomById),
            new { roomId = result.Room.Id },
            result.Room);
    }

    [HttpPost("{roomId}/join")]
    [ProducesResponseType(typeof(StudyRoomParticipantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> JoinRoom(
        string roomId,
        [FromBody] JoinStudyRoomRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        var result = await _studyRoomService.JoinRoomAsync(userId, parsedRoomId, request, cancellationToken);
        return result.Status switch
        {
            StudyRoomJoinStatus.Succeeded => Ok(result.Participant),
            StudyRoomJoinStatus.RoomEnded => Conflict(new { message = result.ErrorMessage ?? "Cannot join an ended study room." }),
            _ => NotFound(new { message = result.ErrorMessage ?? "Study room not found." })
        };
    }

    [HttpPost("{roomId}/leave")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LeaveRoom(
        string roomId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        var status = await _studyRoomService.LeaveRoomAsync(userId, parsedRoomId, cancellationToken);
        return status switch
        {
            StudyRoomLeaveStatus.Succeeded => NoContent(),
            StudyRoomLeaveStatus.NotActiveParticipant => NotFound(new { message = "You are not an active participant in this study room." }),
            _ => NotFound(new { message = "Study room not found." })
        };
    }

    [HttpPost("{roomId}/end")]
    [ProducesResponseType(typeof(StudyRoomDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EndRoom(
        string roomId,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        var result = await _studyRoomService.EndRoomAsync(userId, parsedRoomId, cancellationToken);
        return result.Status switch
        {
            StudyRoomEndStatus.Succeeded => Ok(result.Room),
            StudyRoomEndStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "Only the room host can end this study room." }),
            _ => NotFound(new { message = result.ErrorMessage ?? "Study room not found." })
        };
    }

    [HttpGet("{roomId}/messages")]
    [ProducesResponseType(typeof(PagedResponse<StudyRoomMessageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMessages(
        string roomId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        if (page < 1)
        {
            return BadRequest(new { message = "page must be at least 1." });
        }

        if (pageSize < 1)
        {
            return BadRequest(new { message = "pageSize must be at least 1." });
        }

        var result = await _studyRoomService.GetMessagesAsync(
            userId,
            parsedRoomId,
            page,
            pageSize,
            cancellationToken);

        return result.Status switch
        {
            StudyRoomMessagesAccessStatus.Succeeded => Ok(result.Messages),
            StudyRoomMessagesAccessStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You must join this study room to view its messages." }),
            _ => NotFound(new { message = "Study room not found." })
        };
    }

    [HttpPost("{roomId}/messages")]
    [ProducesResponseType(typeof(StudyRoomMessageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendMessage(
        string roomId,
        [FromBody] CreateStudyRoomMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ControllerHelpers.TryGetUserId(User, out var userId))
        {
            return Unauthorized();
        }

        if (!ControllerHelpers.TryParseGuid(roomId, out var parsedRoomId))
        {
            return BadRequest(new { message = "Invalid roomId." });
        }

        var result = await _studyRoomService.SendMessageAsync(
            userId,
            parsedRoomId,
            request,
            cancellationToken);

        return result.Status switch
        {
            StudyRoomMessageCreateStatus.Succeeded => StatusCode(StatusCodes.Status201Created, result.Message),
            StudyRoomMessageCreateStatus.InvalidInput => BadRequest(
                new { message = result.ErrorMessage ?? "Invalid study room message." }),
            StudyRoomMessageCreateStatus.RoomEnded => Conflict(
                new { message = result.ErrorMessage ?? "Cannot send messages to an ended study room." }),
            StudyRoomMessageCreateStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorMessage ?? "You must be an active participant in this study room to send messages." }),
            _ => NotFound(new { message = result.ErrorMessage ?? "Study room not found." })
        };
    }

    private static bool TryParseOptionalStatus(string? value, out StudyRoomStatus? status)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            status = null;
            return true;
        }

        var trimmed = value.Trim();
        if (int.TryParse(trimmed, out _)
            || !Enum.TryParse<StudyRoomStatus>(trimmed, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed))
        {
            status = null;
            return false;
        }

        status = parsed;
        return true;
    }
}
