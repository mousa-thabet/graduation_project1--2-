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

export function normalizeNotificationSection(section) {
  const clean = String(section ?? "").trim().toLowerCase();
  if (clean === "study") return "study";
  if (clean === "social") return "social";
  return clean || "social";
}

export function toBackendNotificationSection(section) {
  const clean = String(section ?? "").trim().toLowerCase();
  if (clean === "study") return "Study";
  if (clean === "social") return "Social";
  return undefined;
}

export function resolveNotificationI18nKey(rawKey, type) {
  const key = String(rawKey ?? "").trim();
  if (key.startsWith("studyApp.") || key.startsWith("community.") || key.startsWith("uploads.") || key.startsWith("moderation.")) {
    return key;
  }
  if (key.startsWith("notifications.")) {
    return `studyApp.${key}`;
  }
  const typeKey = String(type ?? "general");
  const normalized = typeKey ? typeKey.charAt(0).toLowerCase() + typeKey.slice(1) : "general";
  return `studyApp.notifications.types.${normalized}`;
}

export function mapNotificationActorDto(dto) {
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

export function mapNotificationDto(dto) {
  if (!dto) return null;
  const actor = mapNotificationActorDto(dto.actor);
  const type = String(dto.type ?? "general");
  const section = normalizeNotificationSection(dto.section);
  const createdAt = dto.createdAtUtc ? new Date(dto.createdAtUtc).getTime() : Date.now();

  return {
    id: dto.id,
    type,
    section,
    actor,
    title: dto.title ?? null,
    i18nKey: resolveNotificationI18nKey(dto.i18nKey, type),
    rawI18nKey: dto.i18nKey ?? null,
    link: dto.link ?? null,
    postId: dto.postId ?? null,
    commentId: dto.commentId ?? null,
    studyRoomId: dto.studyRoomId ?? null,
    isRead: Boolean(dto.isRead || dto.readAtUtc),
    createdAtUtc: dto.createdAtUtc ?? null,
    readAtUtc: dto.readAtUtc ?? null,
    createdAt,
  };
}

export function getNotificationsRequest(
  { page = 1, pageSize = 20, section, unreadOnly, token, signal, baseUrl } = {},
) {
  const qs = buildQuery({
    page,
    pageSize,
    section: toBackendNotificationSection(section),
    unreadOnly: typeof unreadOnly === "boolean" ? String(unreadOnly) : undefined,
  });
  return apiRequest(`/api/notifications${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getUnreadNotificationCountRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/notifications/unread-count", {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getNotificationByIdRequest(notificationId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/notifications/${encodeURIComponent(notificationId)}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function markNotificationReadRequest(notificationId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/notifications/${encodeURIComponent(notificationId)}/read`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function markAllNotificationsReadRequest({ section, token, signal, baseUrl } = {}) {
  const qs = buildQuery({ section: toBackendNotificationSection(section) });
  return apiRequest(`/api/notifications/read-all${qs}`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}
