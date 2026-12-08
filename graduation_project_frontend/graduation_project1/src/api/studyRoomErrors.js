import { ApiError } from "./client.js";

export function extractStudyRoomError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "studyApp.streams.serverErrors.requestFailed",
    };
  }

  if (err.code === "missingBaseUrl") {
    return {
      status: 0,
      code: "missingBaseUrl",
      formError: "errors.missingBaseUrl",
    };
  }

  if (err.code === "networkError" || err.code === "timeout") {
    return {
      status: 0,
      code: err.code,
      formError: "errors.networkError",
    };
  }

  if (err.status === 401) {
    return {
      status: 401,
      code: "unauthorized",
      formError: "studyApp.streams.serverErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    const raw = String(err.message || "").toLowerCase();
    if (raw.includes("host")) {
      return {
        status: 403,
        code: "hostOnly",
        formError: "studyApp.streams.serverErrors.hostOnly",
      };
    }
    if (raw.includes("join") || raw.includes("participant")) {
      return {
        status: 403,
        code: "notParticipant",
        formError: "studyApp.streams.serverErrors.notParticipant",
      };
    }
    return {
      status: 403,
      code: "forbidden",
      formError:
        err.message && err.message !== "HTTP 403"
          ? err.message
          : "studyApp.streams.serverErrors.forbidden",
    };
  }

  if (err.status === 404) {
    const raw = String(err.message || "").toLowerCase();
    if (raw.includes("not an active participant")) {
      return {
        status: 404,
        code: "notActiveParticipant",
        formError: "studyApp.streams.serverErrors.notParticipant",
      };
    }
    return {
      status: 404,
      code: "notFound",
      formError:
        err.message && err.message !== "HTTP 404"
          ? err.message
          : "studyApp.streams.serverErrors.notFound",
    };
  }

  if (err.status === 409) {
    const raw = String(err.message || err.errors?.[0] || "").toLowerCase();
    if (raw.includes("ended")) {
      return {
        status: 409,
        code: "roomEnded",
        formError: "studyApp.streams.serverErrors.roomEnded",
      };
    }
    return {
      status: 409,
      code: "conflict",
      formError:
        err.message && err.message !== "HTTP 409"
          ? err.message
          : "studyApp.streams.serverErrors.conflict",
    };
  }

  if (err.status === 429 || err.code === "rateLimited") {
    return {
      status: 429,
      code: "rateLimited",
      formError: "errors.rateLimited",
    };
  }

  if (err.status === 503 || err.status >= 500) {
    return {
      status: err.status,
      code: err.code || "serviceUnavailable",
      formError: "studyApp.streams.serverErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "badRequest",
    formError:
      err.message ||
      (err.errors && err.errors[0]) ||
      "studyApp.streams.serverErrors.badRequest",
  };
}

export function translateStudyRoomMessage(t, value) {
  if (!value) return "";
  if (
    value.startsWith("errors.") ||
    value.startsWith("studyApp.") ||
    value.startsWith("community.")
  ) {
    return t(value);
  }
  return value;
}
