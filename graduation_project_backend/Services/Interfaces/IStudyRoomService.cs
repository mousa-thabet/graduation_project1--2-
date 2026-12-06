using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Study;
using graduation_project_backend.Models.Study;

namespace graduation_project_backend.Services.Interfaces;

public interface IStudyRoomService
{
    Task<PagedResponse<StudyRoomSummaryResponse>> GetRoomsAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        StudyRoomStatus? status = null,
        bool mineOnly = false,
        CancellationToken cancellationToken = default);

    Task<StudyRoomDetailResponse?> GetRoomByIdAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default);

    Task<StudyRoomCreateResult> CreateRoomAsync(
        Guid currentUserId,
        CreateStudyRoomRequest request,
        CancellationToken cancellationToken = default);

    Task<StudyRoomJoinResult> JoinRoomAsync(
        Guid currentUserId,
        Guid roomId,
        JoinStudyRoomRequest? request,
        CancellationToken cancellationToken = default);

    Task<StudyRoomLeaveStatus> LeaveRoomAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default);

    Task<StudyRoomEndResult> EndRoomAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default);

    Task<StudyRoomMessagesResult> GetMessagesAsync(
        Guid currentUserId,
        Guid roomId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<StudyRoomMessageCreateResult> SendMessageAsync(
        Guid currentUserId,
        Guid roomId,
        CreateStudyRoomMessageRequest request,
        CancellationToken cancellationToken = default);
}

public enum StudyRoomCreateStatus
{
    Succeeded,
    InvalidInput
}

public sealed record StudyRoomCreateResult(
    StudyRoomCreateStatus Status,
    StudyRoomDetailResponse? Room,
    string? ErrorMessage = null);

public enum StudyRoomJoinStatus
{
    Succeeded,
    RoomNotFound,
    RoomEnded
}

public sealed record StudyRoomJoinResult(
    StudyRoomJoinStatus Status,
    StudyRoomParticipantResponse? Participant,
    string? ErrorMessage = null);

public enum StudyRoomLeaveStatus
{
    Succeeded,
    RoomNotFound,
    NotActiveParticipant
}

public enum StudyRoomEndStatus
{
    Succeeded,
    RoomNotFound,
    Forbidden
}

public sealed record StudyRoomEndResult(
    StudyRoomEndStatus Status,
    StudyRoomDetailResponse? Room,
    string? ErrorMessage = null);

public enum StudyRoomMessagesAccessStatus
{
    Succeeded,
    RoomNotFound,
    Forbidden
}

public sealed record StudyRoomMessagesResult(
    StudyRoomMessagesAccessStatus Status,
    PagedResponse<StudyRoomMessageResponse>? Messages);

public enum StudyRoomMessageCreateStatus
{
    Succeeded,
    InvalidInput,
    RoomNotFound,
    RoomEnded,
    Forbidden
}

public sealed record StudyRoomMessageCreateResult(
    StudyRoomMessageCreateStatus Status,
    StudyRoomMessageResponse? Message,
    string? ErrorMessage = null);
