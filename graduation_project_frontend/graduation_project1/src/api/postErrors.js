import { ApiError } from "./client.js";

export function extractPostError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "studyApp.postsErrors.requestFailed",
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
      formError: "studyApp.postsErrors.unauthorized",
    };
  }

  if (err.status === 403) {
    return {
      status: 403,
      code: "forbidden",
      formError: err.message && err.message !== "HTTP 403" ? err.message : "studyApp.postsErrors.forbidden",
    };
  }

  if (err.status === 404) {
    return {
      status: 404,
      code: "notFound",
      formError: err.message && err.message !== "HTTP 404" ? err.message : "studyApp.postsErrors.notFound",
    };
  }

  if (err.status === 409) {
    return {
      status: 409,
      code: "conflict",
      formError: err.message && err.message !== "HTTP 409" ? err.message : "studyApp.postsErrors.alreadyVoted",
    };
  }

  if (err.status === 429 || err.code === "rateLimited") {
    return {
      status: 429,
      code: "rateLimited",
      formError: "errors.rateLimited",
    };
  }

  if (err.data?.code === "contentRejected") {
    return {
      status: err.status || 400,
      code: "contentRejected",
      formError: "studyApp.postsErrors.commentRejected",
    };
  }

  if (err.data?.code === "moderationUnavailable") {
    return {
      status: err.status || 503,
      code: "moderationUnavailable",
      formError: "studyApp.postsErrors.moderationUnavailable",
    };
  }

  if (err.status === 503 || err.status >= 500) {
    return {
      status: err.status,
      code: err.code || "serviceUnavailable",
      formError: "studyApp.postsErrors.serviceUnavailable",
    };
  }

  return {
    status: err.status,
    code: err.code || "badRequest",
    formError: err.message || (err.errors && err.errors[0]) || "studyApp.postsErrors.requestFailed",
  };
}

export function translatePostMessage(t, value) {
  if (!value) return "";
  if (value.startsWith("errors.") || value.startsWith("studyApp.") || value.startsWith("community.")) {
    return t(value);
  }
  return value;
}
