using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Study;
using graduation_project_backend.Models.Study;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class StudyRoomService : IStudyRoomService
{
    private const int MaxPageSize = 50;
    private const int MaxTitleLength = 80;
    private const int MaxMessageLength = 200;

    private readonly ApplicationDbContext _dbContext;

    public StudyRoomService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResponse<StudyRoomSummaryResponse>> GetRoomsAsync(
        Guid currentUserId,
        int page,
        int pageSize,
        StudyRoomStatus? status = null,
        bool mineOnly = false,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize, defaultPageSize: 20);

        IQueryable<StudyRoom> query = AccessibleRoomsBaseQuery(currentUserId).AsNoTracking();

        if (mineOnly)
        {
            query = query.Where(room => room.HostUserId == currentUserId
                || room.Participants.Any(participant => participant.UserId == currentUserId));

            if (status.HasValue)
            {
                query = query.Where(room => room.Status == status.Value);
            }
        }
        else if (status == StudyRoomStatus.Ended)
        {
            query = query.Where(room => room.Status == StudyRoomStatus.Ended
                && (room.HostUserId == currentUserId
                    || room.Participants.Any(participant => participant.UserId == currentUserId)));
        }
        else
        {
            query = query.Where(room => room.Status == StudyRoomStatus.Live);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(room => room.StartedAtUtc)
                .ThenByDescending(room => room.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(room => new StudyRoomSummaryResponse
                {
                    Id = room.Id,
                    Host = new StudyRoomUserSummaryResponse
                    {
                        Id = room.HostUser.Id,
                        UserName = room.HostUser.UserName ?? string.Empty,
                        DisplayName = room.HostUser.DisplayName,
                        AvatarMediaId = room.HostUser.AvatarMediaId
                    },
                    Title = room.Title,
                    Status = room.Status.ToString(),
                    FocusMinutes = room.FocusMinutes,
                    BreakMinutes = room.BreakMinutes,
                    IsRecorded = room.IsRecorded,
                    ActiveParticipantCount = room.Participants.Count(participant =>
                        participant.LeftAtUtc == null
                        && participant.User.IsActive
                        && !participant.User.IsDeleted
                        && !_dbContext.Blocks.Any(block =>
                            block.RemovedAtUtc == null
                            && ((block.BlockerId == currentUserId && block.BlockedUserId == participant.UserId)
                                || (block.BlockerId == participant.UserId && block.BlockedUserId == currentUserId)))),
                    IsParticipant = room.Participants.Any(participant =>
                        participant.UserId == currentUserId && participant.LeftAtUtc == null),
                    MyRole = room.Participants
                        .Where(participant => participant.UserId == currentUserId && participant.LeftAtUtc == null)
                        .Select(participant => participant.Role.ToString())
                        .FirstOrDefault(),
                    StartedAtUtc = room.StartedAtUtc,
                    EndedAtUtc = room.EndedAtUtc
                })
                .ToListAsync(cancellationToken);

        return CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount);
    }

    public Task<StudyRoomDetailResponse?> GetRoomByIdAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        return AccessibleRoomsBaseQuery(currentUserId)
            .AsNoTracking()
            .Where(room => room.Id == roomId
                && (room.Status == StudyRoomStatus.Live
                    || room.HostUserId == currentUserId
                    || room.Participants.Any(participant => participant.UserId == currentUserId)))
            .Select(room => new StudyRoomDetailResponse
            {
                Id = room.Id,
                Host = new StudyRoomUserSummaryResponse
                {
                    Id = room.HostUser.Id,
                    UserName = room.HostUser.UserName ?? string.Empty,
                    DisplayName = room.HostUser.DisplayName,
                    AvatarMediaId = room.HostUser.AvatarMediaId
                },
                Title = room.Title,
                Status = room.Status.ToString(),
                FocusMinutes = room.FocusMinutes,
                BreakMinutes = room.BreakMinutes,
                IsRecorded = room.IsRecorded,
                ActiveParticipantCount = room.Participants.Count(participant =>
                    participant.LeftAtUtc == null
                    && participant.User.IsActive
                    && !participant.User.IsDeleted
                    && !_dbContext.Blocks.Any(block =>
                        block.RemovedAtUtc == null
                        && ((block.BlockerId == currentUserId && block.BlockedUserId == participant.UserId)
                            || (block.BlockerId == participant.UserId && block.BlockedUserId == currentUserId)))),
                IsParticipant = room.Participants.Any(participant =>
                    participant.UserId == currentUserId && participant.LeftAtUtc == null),
                MyRole = room.Participants
                    .Where(participant => participant.UserId == currentUserId && participant.LeftAtUtc == null)
                    .Select(participant => participant.Role.ToString())
                    .FirstOrDefault(),
                StartedAtUtc = room.StartedAtUtc,
                EndedAtUtc = room.EndedAtUtc,
                CreatedAtUtc = room.CreatedAtUtc,
                UpdatedAtUtc = room.UpdatedAtUtc,
                Participants = room.Participants
                    .Where(participant => participant.LeftAtUtc == null
                        && participant.User.IsActive
                        && !participant.User.IsDeleted
                        && !_dbContext.Blocks.Any(block =>
                            block.RemovedAtUtc == null
                            && ((block.BlockerId == currentUserId && block.BlockedUserId == participant.UserId)
                                || (block.BlockerId == participant.UserId && block.BlockedUserId == currentUserId))))
                    .OrderBy(participant => participant.JoinedAtUtc)
                    .ThenBy(participant => participant.Id)
                    .Select(participant => new StudyRoomParticipantResponse
                    {
                        Id = participant.Id,
                        StudyRoomId = participant.StudyRoomId,
                        User = new StudyRoomUserSummaryResponse
                        {
                            Id = participant.User.Id,
                            UserName = participant.User.UserName ?? string.Empty,
                            DisplayName = participant.User.DisplayName,
                            AvatarMediaId = participant.User.AvatarMediaId
                        },
                        Role = participant.Role.ToString(),
                        IsCameraEnabled = participant.IsCameraEnabled,
                        IsMicrophoneEnabled = participant.IsMicrophoneEnabled,
                        JoinedAtUtc = participant.JoinedAtUtc,
                        LastHeartbeatAtUtc = participant.LastHeartbeatAtUtc
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<StudyRoomCreateResult> CreateRoomAsync(
        Guid currentUserId,
        CreateStudyRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        var trimmedTitle = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle) || trimmedTitle.Length > MaxTitleLength)
        {
            return new StudyRoomCreateResult(
                StudyRoomCreateStatus.InvalidInput,
                null,
                $"Room title must be between 1 and {MaxTitleLength} characters.");
        }

        if (!IsValidFocusBreakPlan(request.FocusMinutes, request.BreakMinutes))
        {
            return new StudyRoomCreateResult(
                StudyRoomCreateStatus.InvalidInput,
                null,
                "Allowed focus/break plans are 25/5, 50/10, and 90/15 minutes.");
        }

        var nowUtc = DateTime.UtcNow;
        var room = new StudyRoom
        {
            Id = Guid.NewGuid(),
            HostUserId = currentUserId,
            Title = trimmedTitle,
            StartedAtUtc = nowUtc,
            FocusMinutes = request.FocusMinutes,
            BreakMinutes = request.BreakMinutes,
            IsRecorded = request.IsRecorded,
            Status = StudyRoomStatus.Live,
            CreatedAtUtc = nowUtc
        };

        var hostParticipant = new StudyRoomParticipant
        {
            Id = Guid.NewGuid(),
            StudyRoomId = room.Id,
            UserId = currentUserId,
            Role = StudyRoomParticipantRole.Host,
            JoinedAtUtc = nowUtc,
            LastHeartbeatAtUtc = nowUtc,
            IsCameraEnabled = request.IsCameraEnabled,
            IsMicrophoneEnabled = request.IsMicrophoneEnabled,
            CreatedAtUtc = nowUtc
        };

        _dbContext.StudyRooms.Add(room);
        _dbContext.StudyRoomParticipants.Add(hostParticipant);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetRoomByIdAsync(currentUserId, room.Id, cancellationToken);
        return new StudyRoomCreateResult(StudyRoomCreateStatus.Succeeded, created);
    }

    public async Task<StudyRoomJoinResult> JoinRoomAsync(
        Guid currentUserId,
        Guid roomId,
        JoinStudyRoomRequest? request,
        CancellationToken cancellationToken = default)
    {
        var room = await AccessibleRoomsBaseQuery(currentUserId)
            .AsNoTracking()
            .Where(item => item.Id == roomId)
            .Select(item => new
            {
                item.Id,
                item.HostUserId,
                item.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return new StudyRoomJoinResult(StudyRoomJoinStatus.RoomNotFound, null, "Study room not found.");
        }

        if (room.Status != StudyRoomStatus.Live)
        {
            return new StudyRoomJoinResult(
                StudyRoomJoinStatus.RoomEnded,
                null,
                "Cannot join an ended study room.");
        }

        var isCameraEnabled = request?.IsCameraEnabled ?? false;
        var isMicrophoneEnabled = request?.IsMicrophoneEnabled ?? false;
        var resolvedRole = ResolveParticipantRole(
            isHost: room.HostUserId == currentUserId,
            isCameraEnabled,
            isMicrophoneEnabled);

        var nowUtc = DateTime.UtcNow;
        var activeParticipant = await _dbContext.StudyRoomParticipants
            .FirstOrDefaultAsync(
                participant => participant.StudyRoomId == roomId
                    && participant.UserId == currentUserId
                    && participant.LeftAtUtc == null,
                cancellationToken);

        if (activeParticipant is not null)
        {
            activeParticipant.LastHeartbeatAtUtc = nowUtc >= activeParticipant.JoinedAtUtc
                ? nowUtc
                : activeParticipant.JoinedAtUtc;
            activeParticipant.IsCameraEnabled = isCameraEnabled;
            activeParticipant.IsMicrophoneEnabled = isMicrophoneEnabled;
            activeParticipant.Role = resolvedRole;

            await _dbContext.SaveChangesAsync(cancellationToken);

            var updated = await QueryParticipantByIdAsync(activeParticipant.Id, cancellationToken);
            return new StudyRoomJoinResult(StudyRoomJoinStatus.Succeeded, updated);
        }

        var participant = new StudyRoomParticipant
        {
            Id = Guid.NewGuid(),
            StudyRoomId = roomId,
            UserId = currentUserId,
            Role = resolvedRole,
            JoinedAtUtc = nowUtc,
            LastHeartbeatAtUtc = nowUtc,
            IsCameraEnabled = isCameraEnabled,
            IsMicrophoneEnabled = isMicrophoneEnabled,
            CreatedAtUtc = nowUtc
        };

        _dbContext.StudyRoomParticipants.Add(participant);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(participant).State = EntityState.Detached;

            var concurrent = await _dbContext.StudyRoomParticipants
                .AsNoTracking()
                .Where(item => item.StudyRoomId == roomId
                    && item.UserId == currentUserId
                    && item.LeftAtUtc == null)
                .Select(item => item.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (concurrent != Guid.Empty)
            {
                var existingResponse = await QueryParticipantByIdAsync(concurrent, cancellationToken);
                return new StudyRoomJoinResult(StudyRoomJoinStatus.Succeeded, existingResponse);
            }

            throw;
        }

        var createdResponse = await QueryParticipantByIdAsync(participant.Id, cancellationToken);
        return new StudyRoomJoinResult(StudyRoomJoinStatus.Succeeded, createdResponse);
    }

    public async Task<StudyRoomLeaveStatus> LeaveRoomAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        var roomAccessible = await AccessibleRoomsBaseQuery(currentUserId)
            .AsNoTracking()
            .AnyAsync(room => room.Id == roomId, cancellationToken);

        if (!roomAccessible)
        {
            return StudyRoomLeaveStatus.RoomNotFound;
        }

        var activeParticipant = await _dbContext.StudyRoomParticipants
            .FirstOrDefaultAsync(
                participant => participant.StudyRoomId == roomId
                    && participant.UserId == currentUserId
                    && participant.LeftAtUtc == null,
                cancellationToken);

        if (activeParticipant is null)
        {
            return StudyRoomLeaveStatus.NotActiveParticipant;
        }

        var nowUtc = DateTime.UtcNow;
        activeParticipant.LeftAtUtc = nowUtc >= activeParticipant.JoinedAtUtc
            ? nowUtc
            : activeParticipant.JoinedAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return StudyRoomLeaveStatus.Succeeded;
    }

    public async Task<StudyRoomEndResult> EndRoomAsync(
        Guid currentUserId,
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.StudyRooms
            .FirstOrDefaultAsync(
                item => item.Id == roomId
                    && item.HostUser.IsActive
                    && !item.HostUser.IsDeleted,
                cancellationToken);

        if (room is null)
        {
            return new StudyRoomEndResult(StudyRoomEndStatus.RoomNotFound, null, "Study room not found.");
        }

        if (room.HostUserId != currentUserId)
        {
            return new StudyRoomEndResult(
                StudyRoomEndStatus.Forbidden,
                null,
                "Only the room host can end this study room.");
        }

        if (room.Status == StudyRoomStatus.Live)
        {
            var nowUtc = DateTime.UtcNow;
            var endedAtUtc = nowUtc >= room.StartedAtUtc ? nowUtc : room.StartedAtUtc;

            room.Status = StudyRoomStatus.Ended;
            room.EndedAtUtc = endedAtUtc;
            room.UpdatedAtUtc = endedAtUtc;

            var activeParticipants = await _dbContext.StudyRoomParticipants
                .Where(participant => participant.StudyRoomId == roomId && participant.LeftAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var participant in activeParticipants)
            {
                participant.LeftAtUtc = endedAtUtc >= participant.JoinedAtUtc
                    ? endedAtUtc
                    : participant.JoinedAtUtc;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var detail = await GetRoomByIdAsync(currentUserId, roomId, cancellationToken);
        return new StudyRoomEndResult(StudyRoomEndStatus.Succeeded, detail);
    }

    public async Task<StudyRoomMessagesResult> GetMessagesAsync(
        Guid currentUserId,
        Guid roomId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var room = await AccessibleRoomsBaseQuery(currentUserId)
            .AsNoTracking()
            .Where(item => item.Id == roomId)
            .Select(item => new
            {
                item.Id,
                item.HostUserId,
                item.Status,
                HasParticipated = item.Participants.Any(participant => participant.UserId == currentUserId)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return new StudyRoomMessagesResult(StudyRoomMessagesAccessStatus.RoomNotFound, null);
        }

        var hasRoomAccess = room.HostUserId == currentUserId || room.HasParticipated;
        if (!hasRoomAccess)
        {
            return new StudyRoomMessagesResult(
                room.Status == StudyRoomStatus.Ended
                    ? StudyRoomMessagesAccessStatus.RoomNotFound
                    : StudyRoomMessagesAccessStatus.Forbidden,
                null);
        }

        var (normalizedPage, normalizedPageSize) = NormalizePagination(page, pageSize, defaultPageSize: 50);

        var query = _dbContext.StudyRoomMessages
            .AsNoTracking()
            .Where(message => message.StudyRoomId == roomId
                && !_dbContext.Blocks.Any(block =>
                    block.RemovedAtUtc == null
                    && ((block.BlockerId == currentUserId && block.BlockedUserId == message.AuthorId)
                        || (block.BlockerId == message.AuthorId && block.BlockedUserId == currentUserId))));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await query
                .OrderByDescending(message => message.CreatedAtUtc)
                .ThenByDescending(message => message.Id)
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(message => new StudyRoomMessageResponse
                {
                    Id = message.Id,
                    StudyRoomId = message.StudyRoomId,
                    Author = message.Author.IsActive && !message.Author.IsDeleted
                        ? new StudyRoomUserSummaryResponse
                        {
                            Id = message.Author.Id,
                            UserName = message.Author.UserName ?? string.Empty,
                            DisplayName = message.Author.DisplayName,
                            AvatarMediaId = message.Author.AvatarMediaId
                        }
                        : null,
                    Text = message.Text,
                    CreatedAtUtc = message.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

        return new StudyRoomMessagesResult(
            StudyRoomMessagesAccessStatus.Succeeded,
            CreatePagedResponse(items, normalizedPage, normalizedPageSize, totalCount));
    }

    public async Task<StudyRoomMessageCreateResult> SendMessageAsync(
        Guid currentUserId,
        Guid roomId,
        CreateStudyRoomMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var room = await AccessibleRoomsBaseQuery(currentUserId)
            .AsNoTracking()
            .Where(item => item.Id == roomId)
            .Select(item => new
            {
                item.Id,
                item.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return new StudyRoomMessageCreateResult(
                StudyRoomMessageCreateStatus.RoomNotFound,
                null,
                "Study room not found.");
        }

        if (room.Status != StudyRoomStatus.Live)
        {
            return new StudyRoomMessageCreateResult(
                StudyRoomMessageCreateStatus.RoomEnded,
                null,
                "Cannot send messages to an ended study room.");
        }

        var isActiveMember = await _dbContext.StudyRoomParticipants
            .AsNoTracking()
            .AnyAsync(
                participant => participant.StudyRoomId == roomId
                    && participant.UserId == currentUserId
                    && participant.LeftAtUtc == null,
                cancellationToken);

        if (!isActiveMember)
        {
            return new StudyRoomMessageCreateResult(
                StudyRoomMessageCreateStatus.Forbidden,
                null,
                "You must be an active participant in this study room to send messages.");
        }

        var trimmedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmedText) || trimmedText.Length > MaxMessageLength)
        {
            return new StudyRoomMessageCreateResult(
                StudyRoomMessageCreateStatus.InvalidInput,
                null,
                $"Message text must be between 1 and {MaxMessageLength} characters.");
        }

        var message = new StudyRoomMessage
        {
            Id = Guid.NewGuid(),
            StudyRoomId = roomId,
            AuthorId = currentUserId,
            Text = trimmedText,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.StudyRoomMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await _dbContext.StudyRoomMessages
            .AsNoTracking()
            .Where(item => item.Id == message.Id)
            .Select(item => new StudyRoomMessageResponse
            {
                Id = item.Id,
                StudyRoomId = item.StudyRoomId,
                Author = item.Author.IsActive && !item.Author.IsDeleted
                    ? new StudyRoomUserSummaryResponse
                    {
                        Id = item.Author.Id,
                        UserName = item.Author.UserName ?? string.Empty,
                        DisplayName = item.Author.DisplayName,
                        AvatarMediaId = item.Author.AvatarMediaId
                    }
                    : null,
                Text = item.Text,
                CreatedAtUtc = item.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new StudyRoomMessageCreateResult(StudyRoomMessageCreateStatus.Succeeded, created);
    }

    private IQueryable<StudyRoom> AccessibleRoomsBaseQuery(Guid currentUserId)
    {
        return _dbContext.StudyRooms
            .Where(room => room.HostUser.IsActive
                && !room.HostUser.IsDeleted
                && !_dbContext.Blocks.Any(block =>
                    block.RemovedAtUtc == null
                    && ((block.BlockerId == currentUserId && block.BlockedUserId == room.HostUserId)
                        || (block.BlockerId == room.HostUserId && block.BlockedUserId == currentUserId))));
    }

    private Task<StudyRoomParticipantResponse?> QueryParticipantByIdAsync(
        Guid participantId,
        CancellationToken cancellationToken)
    {
        return _dbContext.StudyRoomParticipants
            .AsNoTracking()
            .Where(participant => participant.Id == participantId)
            .Select(participant => new StudyRoomParticipantResponse
            {
                Id = participant.Id,
                StudyRoomId = participant.StudyRoomId,
                User = new StudyRoomUserSummaryResponse
                {
                    Id = participant.User.Id,
                    UserName = participant.User.UserName ?? string.Empty,
                    DisplayName = participant.User.DisplayName,
                    AvatarMediaId = participant.User.AvatarMediaId
                },
                Role = participant.Role.ToString(),
                IsCameraEnabled = participant.IsCameraEnabled,
                IsMicrophoneEnabled = participant.IsMicrophoneEnabled,
                JoinedAtUtc = participant.JoinedAtUtc,
                LastHeartbeatAtUtc = participant.LastHeartbeatAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool IsValidFocusBreakPlan(int focusMinutes, int breakMinutes)
    {
        return (focusMinutes == 25 && breakMinutes == 5)
            || (focusMinutes == 50 && breakMinutes == 10)
            || (focusMinutes == 90 && breakMinutes == 15);
    }

    private static StudyRoomParticipantRole ResolveParticipantRole(
        bool isHost,
        bool isCameraEnabled,
        bool isMicrophoneEnabled)
    {
        if (isHost)
        {
            return StudyRoomParticipantRole.Host;
        }

        return isCameraEnabled || isMicrophoneEnabled
            ? StudyRoomParticipantRole.Participant
            : StudyRoomParticipantRole.Viewer;
    }

    private static (int Page, int PageSize) NormalizePagination(int page, int pageSize, int defaultPageSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? defaultPageSize : Math.Min(pageSize, MaxPageSize);
        return (normalizedPage, normalizedPageSize);
    }

    private static PagedResponse<T> CreatePagedResponse<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResponse<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1 && totalPages > 0
        };
    }
}
