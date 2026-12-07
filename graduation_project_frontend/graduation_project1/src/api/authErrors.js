import { ApiError } from "./client.js";

/**
 * Normalizes an error thrown by auth API calls into { formError, fieldErrors }
 * where values may be i18n keys ("errors.*") or direct server messages.
 */
export function extractAuthErrors(err, { isLogin = false, isForgotPassword = false } = {}) {
  if (!(err instanceof ApiError)) {
    return { formError: "errors.authFailed", fieldErrors: {} };
  }

  if (err.code === "missingBaseUrl") {
    return { formError: "errors.missingBaseUrl", fieldErrors: {} };
  }

  if (err.code === "networkError" || err.code === "timeout") {
    return { formError: "errors.networkError", fieldErrors: {} };
  }

  if (err.status === 404 || err.code === "notFound") {
    return {
      formError: err.message && err.message !== "HTTP 404" ? err.message : "errors.notFound",
      fieldErrors: {},
    };
  }

  if (err.status === 429 || err.code === "rateLimited") {
    return { formError: "errors.rateLimited", fieldErrors: {} };
  }

  if (err.status === 503 || err.code === "serviceUnavailable") {
    const fallbackKey = isForgotPassword ? "errors.emailServiceUnavailable" : "errors.serviceUnavailable";
    return {
      formError: err.message && err.message !== "HTTP 503" ? err.message : fallbackKey,
      fieldErrors: {},
    };
  }

  if (isLogin && err.status === 401) {
    return {
      formError: err.message || "errors.invalidCredentials",
      fieldErrors: {},
    };
  }

  const fieldErrors = { ...err.fieldErrors };
  let formError = "";

  if (Object.keys(fieldErrors).length === 0) {
    formError = err.message || (err.errors && err.errors[0]) || "errors.authFailed";
  } else if (err.errors && err.errors.length > Object.keys(fieldErrors).length) {
    formError = err.message;
  }

  return { formError, fieldErrors };
}

export function translateAuthMessage(t, value) {
  if (!value) return "";
  if (
    value.startsWith("errors.") ||
    value.startsWith("login.") ||
    value.startsWith("register.") ||
    value.startsWith("forgot.")
  ) {
    return t(value);
  }
  return value;
}
