const DEFAULT_API_TIMEOUT_MS = 15000;

let unauthorizedHandler = null;

export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = typeof handler === "function" ? handler : null;
}

function upgradeInsecureApiUrlIfNeeded(url) {
  if (typeof window === "undefined" || window.location?.protocol !== "https:") {
    return url;
  }

  try {
    const parsed = new URL(url);
    const host = parsed.hostname.toLowerCase();
    const isLoopback = host === "localhost" || host === "127.0.0.1" || host === "[::1]";
    if (parsed.protocol === "http:" && !isLoopback) {
      parsed.protocol = "https:";
      return parsed.toString().replace(/\/+$/, "");
    }
  } catch {
    // Keep non-URL values unchanged
  }

  return url;
}

function readRawApiBaseUrl() {
  const runtimeRaw =
    typeof window !== "undefined" && typeof window.__AREATK_CONFIG__?.apiBaseUrl === "string"
      ? window.__AREATK_CONFIG__.apiBaseUrl.trim()
      : "";
  if (runtimeRaw) return runtimeRaw;
  return String(import.meta.env?.VITE_API_BASE_URL ?? "").trim();
}

function resolveApiBaseConfig(rawInput) {
  const raw = rawInput === undefined ? readRawApiBaseUrl() : String(rawInput ?? "").trim();
  if (!raw) {
    return { baseUrl: "", isConfigured: false };
  }

  if (raw === "/") {
    return { baseUrl: "", isConfigured: true };
  }

  const trimmed = raw.replace(/\/+$/, "");
  return {
    baseUrl: upgradeInsecureApiUrlIfNeeded(trimmed),
    isConfigured: Boolean(trimmed),
  };
}

export function getApiBaseUrl() {
  return resolveApiBaseConfig().baseUrl;
}

export class ApiError extends Error {
  constructor({ status = 0, code = "unknown", message = "", fieldErrors = {}, errors = [], data = null } = {}) {
    super(message || code);
    this.name = "ApiError";
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
    this.errors = errors;
    this.data = data;
  }
}

function toCamelKey(key) {
  if (!key) return "";
  return key.charAt(0).toLowerCase() + key.slice(1);
}

function normalizeErrorPayload(status, data, fallbackText) {
  let code = "requestFailed";
  if (status === 400) code = "badRequest";
  else if (status === 401) code = "unauthorized";
  else if (status === 403) code = "forbidden";
  else if (status === 404) code = "notFound";
  else if (status === 429) code = "rateLimited";
  else if (status === 503) code = "serviceUnavailable";
  else if (status >= 500) code = "serverError";

  const fieldErrors = {};
  const errors = [];

  if (data && typeof data === "object") {
    if (Array.isArray(data.errors)) {
      for (const item of data.errors) {
        if (item != null && String(item).trim()) {
          errors.push(String(item).trim());
        }
      }
    } else if (data.errors && typeof data.errors === "object") {
      for (const [rawField, messages] of Object.entries(data.errors)) {
        const list = Array.isArray(messages) ? messages : [messages];
        const firstMsg = list.find((m) => m != null && String(m).trim());
        if (firstMsg) {
          const text = String(firstMsg).trim();
          fieldErrors[toCamelKey(rawField)] = text;
          errors.push(text);
        }
      }
    }

    const message =
      (typeof data.message === "string" && data.message.trim()) ||
      (typeof data.detail === "string" && data.detail.trim()) ||
      errors[0] ||
      (typeof data.title === "string" && data.title.trim()) ||
      fallbackText ||
      `HTTP ${status}`;

    return { code, message, fieldErrors, errors };
  }

  return {
    code,
    message: (typeof fallbackText === "string" && fallbackText.trim()) || `HTTP ${status}`,
    fieldErrors,
    errors,
  };
}

export async function apiRequest(
  path,
  {
    method = "GET",
    body,
    token,
    headers = {},
    signal,
    baseUrl,
    skipUnauthorizedHandler = false,
    timeoutMs = DEFAULT_API_TIMEOUT_MS,
  } = {},
) {
  const resolvedBase = resolveApiBaseConfig(baseUrl);
  if (!resolvedBase.isConfigured) {
    throw new ApiError({
      status: 0,
      code: "missingBaseUrl",
      message: "VITE_API_BASE_URL is not configured.",
    });
  }

  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  const url = `${resolvedBase.baseUrl}${normalizedPath}`;

  const requestHeaders = { ...headers };
  if (token) {
    requestHeaders.Authorization = `Bearer ${token}`;
  }

  let payload;
  if (body !== undefined) {
    if (typeof FormData !== "undefined" && body instanceof FormData) {
      payload = body;
    } else {
      requestHeaders["Content-Type"] = requestHeaders["Content-Type"] ?? "application/json";
      payload = JSON.stringify(body);
    }
  }

  const resolvedTimeoutMs =
    typeof timeoutMs === "number" && Number.isFinite(timeoutMs) && timeoutMs > 0
      ? timeoutMs
      : DEFAULT_API_TIMEOUT_MS;
  const controller = !signal ? new AbortController() : null;
  const timeoutId = controller
    ? setTimeout(() => controller.abort(), resolvedTimeoutMs)
    : null;

  let response;
  try {
    response = await fetch(url, {
      method,
      headers: requestHeaders,
      body: payload,
      signal: signal ?? controller?.signal,
    });
  } catch (err) {
    if (timeoutId) clearTimeout(timeoutId);
    const isAbort = err?.name === "AbortError";
    const isCallerAbort = Boolean(signal?.aborted);
    throw new ApiError({
      status: 0,
      code: isCallerAbort ? "aborted" : isAbort ? "timeout" : "networkError",
      message: isCallerAbort ? "Request aborted." : isAbort ? "Request timed out." : "Network request failed.",
    });
  }

  if (timeoutId) clearTimeout(timeoutId);

  const rawText = await response.text();
  let data = null;
  if (rawText) {
    const contentType = response.headers?.get?.("content-type") ?? "";
    if (contentType.includes("json") || rawText.startsWith("{") || rawText.startsWith("[")) {
      try {
        data = JSON.parse(rawText);
      } catch {
        data = null;
      }
    }
  }

  if (!response.ok) {
    if (response.status === 401 && token && !skipUnauthorizedHandler && unauthorizedHandler) {
      unauthorizedHandler();
    }
    const normalized = normalizeErrorPayload(response.status, data, data ? "" : rawText);
    throw new ApiError({
      status: response.status,
      ...normalized,
      data,
    });
  }

  return data;
}
