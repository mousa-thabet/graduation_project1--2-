import { ApiError } from "./client.js";

export function extractCommunityError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "community.serverErrors.requestFailed",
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
      formError: "community.serverErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    return {
      status: 403,
      code: "forbidden",
      formError:
        err.message && err.message !== "HTTP 403"
          ? err.message
          : "community.serverErrors.forbidden",
    };
  }

  if (err.status === 404) {
    return {
      status: 404,
      code: "notFound",
      formError:
        err.message && err.message !== "HTTP 404"
          ? err.message
          : "community.serverErrors.notFound",
    };
  }

  if (err.status === 409) {
    const rawMsg = String(err.message || err.errors?.[0] || "").toLowerCase();
    if (rawMsg.includes("already")) {
      return {
        status: 409,
        code: "alreadyMember",
        formError: "community.serverErrors.alreadyMember",
      };
    }
    if (rawMsg.includes("not an active member") || rawMsg.includes("not a member")) {
      return {
        status: 409,
        code: "notMember",
        formError: "community.serverErrors.notMember",
      };
    }
    return {
      status: 409,
      code: "conflict",
      formError:
        err.message && err.message !== "HTTP 409"
          ? err.message
          : "community.serverErrors.conflict",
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
      formError: "community.serverErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "badRequest",
    formError:
      err.message ||
      (err.errors && err.errors[0]) ||
      "community.serverErrors.requestFailed",
  };
}

export function translateCommunityMessage(t, value) {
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
