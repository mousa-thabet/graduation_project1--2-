import { ApiError } from "./client.js";

export function extractExamError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "community.exams.serverErrors.requestFailed",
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
      formError: "community.exams.serverErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    return {
      status: 403,
      code: "forbidden",
      formError:
        err.message && err.message !== "HTTP 403"
          ? err.message
          : "community.exams.serverErrors.forbidden",
    };
  }

  if (err.status === 404) {
    return {
      status: 404,
      code: "notFound",
      formError:
        err.message && err.message !== "HTTP 404"
          ? err.message
          : "community.exams.serverErrors.notFound",
    };
  }

  if (err.status === 409) {
    const raw = String(err.message || err.errors?.[0] || "").toLowerCase();
    if (raw.includes("already")) {
      return {
        status: 409,
        code: "alreadySubmitted",
        formError: "community.exams.serverErrors.alreadySubmitted",
      };
    }
    if (raw.includes("not been submitted") || raw.includes("not submitted")) {
      return {
        status: 409,
        code: "notSubmittedYet",
        formError: "community.exams.serverErrors.notSubmittedYet",
      };
    }
    return {
      status: 409,
      code: "conflict",
      formError:
        err.message && err.message !== "HTTP 409"
          ? err.message
          : "community.exams.serverErrors.conflict",
    };
  }

  if (err.status === 400) {
    const raw = String(err.message || err.errors?.[0] || "").toLowerCase();
    if (raw.includes("expired") || raw.includes("time limit")) {
      return {
        status: 400,
        code: "expired",
        formError: "community.exams.serverErrors.expired",
      };
    }
    return {
      status: 400,
      code: "badRequest",
      formError:
        err.message ||
        (err.errors && err.errors[0]) ||
        "community.exams.serverErrors.badRequest",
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
      formError: "community.exams.serverErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "requestFailed",
    formError:
      err.message ||
      (err.errors && err.errors[0]) ||
      "community.exams.serverErrors.requestFailed",
  };
}

export function translateExamMessage(t, value) {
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
