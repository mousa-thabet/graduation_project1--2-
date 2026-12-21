import { apiRequest, getApiBaseUrl } from "./client.js";

export const MEDIA_PURPOSE = {
  GENERAL: "General",
  AVATAR: "Avatar",
  PROFILE_COVER: "ProfileCover",
  POST_ATTACHMENT: "PostAttachment",
};

export const ALLOWED_IMAGE_MIME_TYPES = new Set([
  "image/jpeg",
  "image/png",
  "image/webp",
  "image/gif",
]);

export const ALLOWED_IMAGE_EXTENSIONS = new Set([".jpg", ".jpeg", ".png", ".webp", ".gif"]);

// Backend allows up to 10 MB; frontend form validation keeps <= 5 MB per UI limit.
export const MAX_IMAGE_UPLOAD_BYTES = 5 * 1024 * 1024;
export const MEDIA_UPLOAD_TIMEOUT_MS = 120000;

export function isGuid(value) {
  return typeof value === "string" && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value.trim());
}

export function validateProfileImageFile(file, maxBytes = MAX_IMAGE_UPLOAD_BYTES) {
  if (!file || typeof file.size !== "number" || file.size <= 0) {
    return "empty";
  }

  if (file.size > maxBytes) {
    return "tooLarge";
  }

  const name = String(file.name ?? "").trim().toLowerCase();
  const dotIndex = name.lastIndexOf(".");
  const ext = dotIndex >= 0 ? name.slice(dotIndex) : "";
  if (ext && !ALLOWED_IMAGE_EXTENSIONS.has(ext)) {
    return "invalidType";
  }

  const mime = String(file.type ?? "").split(";")[0].trim().toLowerCase();
  if (mime && !ALLOWED_IMAGE_MIME_TYPES.has(mime)) {
    return "invalidType";
  }

  if (!ext && !mime) {
    return "invalidType";
  }

  return null;
}

export function buildMediaContentPath(mediaId) {
  if (!mediaId) return null;
  const cleanId = String(mediaId).trim();
  if (!cleanId) return null;
  return `/api/media/${encodeURIComponent(cleanId)}/content`;
}

export function resolveMediaContentUrl(source, { baseUrl = getApiBaseUrl() } = {}) {
  if (!source) return null;

  let raw = "";
  if (typeof source === "object") {
    raw = source.contentUrl || (source.id ? buildMediaContentPath(source.id) : "") || "";
  } else {
    raw = String(source).trim();
  }

  if (!raw) return null;

  if (/^(https?:|blob:|data:)/i.test(raw)) {
    return raw;
  }

  // Never treat a bare mediaId UUID as an image URL.
  if (!raw.startsWith("/")) {
    return null;
  }

  const cleanBase = String(baseUrl ?? "").trim().replace(/\/+$/, "");
  return cleanBase ? `${cleanBase}${raw}` : raw;
}

export function uploadMediaRequest(
  { file, purpose = MEDIA_PURPOSE.GENERAL, durationSeconds },
  { token, signal, baseUrl } = {},
) {
  const formData = new FormData();
  formData.append("File", file);
  formData.append("Purpose", purpose);

  if (durationSeconds !== undefined && durationSeconds !== null) {
    formData.append("DurationSeconds", String(durationSeconds));
  }

  return apiRequest("/api/media/upload", {
    method: "POST",
    body: formData,
    token,
    signal,
    baseUrl,
    timeoutMs: MEDIA_UPLOAD_TIMEOUT_MS,
  });
}

export function getMediaMetadataRequest(mediaId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/media/${encodeURIComponent(mediaId)}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

const POST_ATTACHMENT_RULES = new Map([
  [".jpg", { maxBytes: 10 * 1024 * 1024, mimes: new Set(["image/jpeg"]) }],
  [".jpeg", { maxBytes: 10 * 1024 * 1024, mimes: new Set(["image/jpeg"]) }],
  [".png", { maxBytes: 10 * 1024 * 1024, mimes: new Set(["image/png"]) }],
  [".webp", { maxBytes: 10 * 1024 * 1024, mimes: new Set(["image/webp"]) }],
  [".gif", { maxBytes: 10 * 1024 * 1024, mimes: new Set(["image/gif"]) }],
  [".mp3", { maxBytes: 15 * 1024 * 1024, mimes: new Set(["audio/mpeg", "audio/mp3"]) }],
  [".wav", { maxBytes: 15 * 1024 * 1024, mimes: new Set(["audio/wav", "audio/x-wav", "audio/wave"]) }],
  [".ogg", { maxBytes: 15 * 1024 * 1024, mimes: new Set(["audio/ogg", "application/ogg"]) }],
  [".m4a", { maxBytes: 15 * 1024 * 1024, mimes: new Set(["audio/mp4", "audio/x-m4a"]) }],
  [".mp4", { maxBytes: 60 * 1024 * 1024, mimes: new Set(["video/mp4"]) }],
  [".webm", { maxBytes: 60 * 1024 * 1024, mimes: new Set(["video/webm", "audio/webm"]) }],
]);

export function validatePostAttachmentFile(file) {
  if (!file || typeof file.size !== "number" || file.size <= 0) return "empty";

  const name = String(file.name ?? "").trim().toLowerCase();
  const dotIndex = name.lastIndexOf(".");
  const ext = dotIndex >= 0 ? name.slice(dotIndex) : "";
  const rule = POST_ATTACHMENT_RULES.get(ext);
  if (!rule) return "invalidType";

  const mime = String(file.type ?? "").split(";")[0].trim().toLowerCase();
  if (mime && !rule.mimes.has(mime)) return "invalidType";

  if (file.size > rule.maxBytes) return "tooLarge";
  return null;
}

export function uploadPostAttachmentRequest(file, { token, durationSeconds, signal, baseUrl } = {}) {
  return uploadMediaRequest(
    { file, purpose: MEDIA_PURPOSE.POST_ATTACHMENT, durationSeconds },
    { token, signal, baseUrl },
  );
}
