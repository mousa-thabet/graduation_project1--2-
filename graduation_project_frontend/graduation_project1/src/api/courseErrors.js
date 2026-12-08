import { ApiError } from "./client.js";

export function extractCourseError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "community.courses.serverErrors.requestFailed",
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
      formError: "community.courses.serverErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    const raw = String(err.message || "").toLowerCase();
    if (raw.includes("enrolled")) {
      return {
        status: 403,
        code: "notEnrolled",
        formError: "community.courses.serverErrors.notEnrolled",
      };
    }
    return {
      status: 403,
      code: "forbidden",
      formError:
        err.message && err.message !== "HTTP 403"
          ? err.message
          : "community.courses.serverErrors.forbidden",
    };
  }

  if (err.status === 404) {
    const raw = String(err.message || "").toLowerCase();
    if (raw.includes("enrollment")) {
      return {
        status: 404,
        code: "enrollmentNotFound",
        formError: "community.courses.serverErrors.notEnrolled",
      };
    }
    return {
      status: 404,
      code: "notFound",
      formError:
        err.message && err.message !== "HTTP 404"
          ? err.message
          : "community.courses.serverErrors.notFound",
    };
  }

  if (err.status === 409) {
    const raw = String(err.message || err.errors?.[0] || "").toLowerCase();
    if (raw.includes("already enrolled")) {
      return {
        status: 409,
        code: "alreadyEnrolled",
        formError: "community.courses.serverErrors.alreadyEnrolled",
      };
    }
    return {
      status: 409,
      code: "conflict",
      formError:
        err.message && err.message !== "HTTP 409"
          ? err.message
          : "community.courses.serverErrors.conflict",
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
      formError: "community.courses.serverErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "badRequest",
    formError:
      err.message ||
      (err.errors && err.errors[0]) ||
      "community.courses.serverErrors.badRequest",
  };
}

export function translateCourseMessage(t, value) {
  if (!value) return "";
  if (
    value.startsWith("errors.") ||
    value.startsWith("community.") ||
    value.startsWith("studyApp.")
  ) {
    return t(value);
  }
  return value;
}
