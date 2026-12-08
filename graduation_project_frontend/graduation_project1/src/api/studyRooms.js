import { apiRequest } from "./client.js";

function buildQuery(params = {}) {
  const sp = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && String(value).trim() !== "") {
      sp.set(key, String(value));
    }
  }
  const qs = sp.toString();
  return qs ? `?${qs}` : "";
}

export function mapStudyRoomUserDto(dto) {
  if (!dto) return null;
  const userName = dto.userName ?? "";
  const displayName = dto.displayName || userName || "";
  return {
    id: dto.id,
    userName,
    displayName,
    name: displayName,
    handle: userName || dto.id || "",
    avatarMediaId: dto.avatarMediaId ?? null,
    avatar: dto.avatarMediaId ? `/api/media/${dto.avatarMediaId}` : null,
  };
}

export function mapStudyRoomParticipantDto(dto) {
  if (!dto) return null;
  const user = mapStudyRoomUserDto(dto.user);
  const cam = Boolean(dto.isCameraEnabled);
  const mic = Boolean(dto.isMicrophoneEnabled);

  return {
    id: user?.id ?? dto.id,
    participantId: dto.id,
    studyRoomId: dto.studyRoomId,
    user,
    name: user?.name ?? "",
    handle: user?.handle ?? "",
    avatar: user?.avatar ?? null,
    role: String(dto.role ?? "Viewer"),
    cam,
    mic,
    isCameraEnabled: cam,
    isMicrophoneEnabled: mic,
    joinedAtUtc: dto.joinedAtUtc ?? null,
    lastHeartbeatAtUtc: dto.lastHeartbeatAtUtc ?? null,
  };
}

export function mapStudyRoomMessageDto(dto, { currentUserId } = {}) {
  if (!dto) return null;
  const author = dto.author
    ? mapStudyRoomUserDto(dto.author)
    : { id: "deleted", userName: "", displayName: "", name: "User", handle: "", avatar: null };
  const isMine = Boolean(
    currentUserId &&
      dto.author?.id &&
      String(dto.author.id).toLowerCase() === String(currentUserId).toLowerCase(),
  );

  return {
    id: dto.id,
    studyRoomId: dto.studyRoomId,
    author,
    text: dto.text ?? "",
    createdAtUtc: dto.createdAtUtc ?? null,
    createdAt: dto.createdAtUtc ? new Date(dto.createdAtUtc).getTime() : Date.now(),
    isMine,
  };
}

export function mapStudyRoomDto(dto, { currentUserId } = {}) {
  if (!dto) return null;
  const host = mapStudyRoomUserDto(dto.host) ?? {
    id: "",
    userName: "",
    displayName: "",
    name: "",
    handle: "",
    avatar: null,
  };
  const focusMinutes = Number(dto.focusMinutes ?? 25);
  const breakMinutes = Number(dto.breakMinutes ?? 5);
  const status = String(dto.status ?? "Live");
  const isLive = status.toLowerCase() === "live";
  const startedAt = dto.startedAtUtc ? new Date(dto.startedAtUtc).getTime() : Date.now();
  const endedAt = dto.endedAtUtc ? new Date(dto.endedAtUtc).getTime() : null;
  const duration =
    endedAt && startedAt ? Math.max(1, Math.round((endedAt - startedAt) / 60000)) : 0;

  const isMine = Boolean(
    currentUserId &&
      host.id &&
      String(host.id).toLowerCase() === String(currentUserId).toLowerCase(),
  );

  const participants = Array.isArray(dto.participants)
    ? dto.participants.map(mapStudyRoomParticipantDto).filter(Boolean)
    : [];

  return {
    id: dto.id,
    host,
    isMine,
    title: dto.title ?? "",
    status,
    isLive,
    isServerEnded: !isLive,
    focusMinutes,
    breakMinutes,
    timer: { focus: focusMinutes, break: breakMinutes },
    isRecorded: Boolean(dto.isRecorded),
    activeParticipantCount: Number(dto.activeParticipantCount ?? participants.length),
    viewers: Number(dto.activeParticipantCount ?? participants.length),
    isParticipant: Boolean(dto.isParticipant),
    myRole: dto.myRole ?? null,
    startedAtUtc: dto.startedAtUtc ?? null,
    startedAt,
    endedAtUtc: dto.endedAtUtc ?? null,
    endedAt,
    duration,
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
    participants,
    hasLoadedDetails: Array.isArray(dto.participants),
    messages: [],
  };
}

export function getStudyRoomsRequest(
  { page = 1, pageSize = 20, status, mineOnly = false, token, signal, baseUrl } = {},
) {
  const qs = buildQuery({
    page,
    pageSize,
    status,
    mineOnly: mineOnly ? "true" : undefined,
  });
  return apiRequest(`/api/study-rooms${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getStudyRoomByIdRequest(roomId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function createStudyRoomRequest(
  {
    title,
    focusMinutes = 25,
    breakMinutes = 5,
    isRecorded = false,
    isCameraEnabled = false,
    isMicrophoneEnabled = false,
  },
  { token, signal, baseUrl } = {},
) {
  return apiRequest("/api/study-rooms", {
    method: "POST",
    body: {
      title,
      focusMinutes,
      breakMinutes,
      isRecorded: Boolean(isRecorded),
      isCameraEnabled: Boolean(isCameraEnabled),
      isMicrophoneEnabled: Boolean(isMicrophoneEnabled),
    },
    token,
    signal,
    baseUrl,
  });
}

export function joinStudyRoomRequest(
  roomId,
  { isCameraEnabled = false, isMicrophoneEnabled = false } = {},
  { token, signal, baseUrl } = {},
) {
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}/join`, {
    method: "POST",
    body: {
      isCameraEnabled: Boolean(isCameraEnabled),
      isMicrophoneEnabled: Boolean(isMicrophoneEnabled),
    },
    token,
    signal,
    baseUrl,
  });
}

export function leaveStudyRoomRequest(roomId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}/leave`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function endStudyRoomRequest(roomId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}/end`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function getStudyRoomMessagesRequest(
  roomId,
  { page = 1, pageSize = 50, token, signal, baseUrl } = {},
) {
  const qs = buildQuery({ page, pageSize });
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}/messages${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function sendStudyRoomMessageRequest(roomId, text, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/study-rooms/${encodeURIComponent(roomId)}/messages`, {
    method: "POST",
    body: { text },
    token,
    signal,
    baseUrl,
  });
}
