import { ApiError } from "./client.js";

export function extractNotificationError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "studyApp.notifications.serverErrors.requestFailed",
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
      formError: "studyApp.notifications.serverErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    return {
      status: 403,
      code: "forbidden",
      formError:
        err.message && err.message !== "HTTP 403" && err.message !== err.code
          ? err.message
          : "studyApp.notifications.serverErrors.forbidden",
    };
  }

  if (err.status === 404) {
    return {
      status: 404,
      code: "notFound",
      formError:
        err.message && err.message !== "HTTP 404" && err.message !== err.code
          ? err.message
          : "studyApp.notifications.serverErrors.notFound",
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
      formError: "studyApp.notifications.serverErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "badRequest",
    formError:
      err.message ||
      (err.errors && err.errors[0]) ||
      "studyApp.notifications.serverErrors.badRequest",
  };
}

export function translateNotificationMessage(t, value) {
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
