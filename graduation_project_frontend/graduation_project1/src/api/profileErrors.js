import { ApiError } from "./client.js";

const FIELD_MAP = {
  displayName: "name",
  avatarMediaId: "avatar",
  coverMediaId: "cover",
  bio: "bio",
  university: "university",
  location: "location",
  website: "website",
  headline: "headline",
};

export function extractProfileError(err) {
  if (!(err instanceof ApiError)) {
    return {
      status: 0,
      code: "unknown",
      formError: "studyApp.profile.saveError",
      fieldErrors: {},
    };
  }

  if (err.code === "missingBaseUrl") {
    return {
      status: 0,
      code: "missingBaseUrl",
      formError: "errors.missingBaseUrl",
      fieldErrors: {},
    };
  }

  if (err.code === "networkError" || err.code === "timeout") {
    return {
      status: 0,
      code: err.code,
      formError: "errors.networkError",
      fieldErrors: {},
    };
  }

  if (err.status === 401) {
    return {
      status: 401,
      code: "unauthorized",
      formError: "studyApp.profile.unauthorized",
      fieldErrors: {},
    };
  }

  if (err.status === 404) {
    return {
      status: 404,
      code: "notFound",
      formError: "studyApp.profile.notFound",
      fieldErrors: {},
    };
  }

  if (err.status === 429 || err.code === "rateLimited") {
    return {
      status: 429,
      code: "rateLimited",
      formError: "errors.rateLimited",
      fieldErrors: {},
    };
  }

  if (err.status === 503 || err.status >= 500) {
    return {
      status: err.status,
      code: err.code || "serviceUnavailable",
      formError: "studyApp.profile.serviceUnavailable",
      fieldErrors: {},
    };
  }

  const fieldErrors = {};
  if (err.fieldErrors) {
    for (const [key, msg] of Object.entries(err.fieldErrors)) {
      const targetKey = FIELD_MAP[key] ?? key;
      fieldErrors[targetKey] = msg;
    }
  }

  return {
    status: err.status,
    code: err.code,
    formError: Object.keys(fieldErrors).length === 0 ? err.message || "studyApp.profile.saveError" : "",
    fieldErrors,
  };
}

export function translateProfileMessage(t, value) {
  if (!value) return "";
  if (value.startsWith("errors.") || value.startsWith("studyApp.") || value.startsWith("community.")) {
    return t(value);
  }
  return value;
}
