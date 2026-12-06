import { apiRequest } from "./client.js";

export function registerRequest({ username, email, password, confirmPassword, terms }) {
  return apiRequest("/api/auth/register", {
    method: "POST",
    body: {
      username,
      email,
      password,
      confirmPassword,
      terms,
    },
  });
}

export function loginRequest({ account, password }) {
  return apiRequest("/api/auth/login", {
    method: "POST",
    body: {
      account,
      password,
    },
  });
}

export function getCurrentUser(token, options = {}) {
  return apiRequest("/api/auth/me", {
    method: "GET",
    token,
    ...options,
  });
}

export function forgotPasswordRequest({ account }) {
  return apiRequest("/api/auth/forgot-password", {
    method: "POST",
    body: {
      account,
    },
  });
}

export function resetPasswordRequest({ account, code, newPassword, confirmPassword }) {
  return apiRequest("/api/auth/reset-password", {
    method: "POST",
    body: {
      account,
      code,
      newPassword,
      confirmPassword,
    },
  });
}
