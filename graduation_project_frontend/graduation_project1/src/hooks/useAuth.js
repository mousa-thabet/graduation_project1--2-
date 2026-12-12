import { useEffect, useState } from "react";
import { getCurrentUser, loginRequest, registerRequest } from "../api/auth.js";
import { ApiError, setUnauthorizedHandler } from "../api/client.js";

export const AUTH_KEY = "areatk-auth";
const ADMIN_SESSION_KEY = "areatk-admin-session";
const MAX_TIMEOUT_MS = 2147483647;

function isSessionExpired(session) {
  if (!session || !session.token || !session.user) return true;
  if (typeof session.expiresAt !== "number" || Number.isNaN(session.expiresAt)) return true;
  return session.expiresAt <= Date.now();
}

export function readStoredSession() {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem(AUTH_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (isSessionExpired(parsed)) {
      localStorage.removeItem(AUTH_KEY);
      sessionStorage.removeItem(ADMIN_SESSION_KEY);
      return null;
    }
    return parsed;
  } catch {
    localStorage.removeItem(AUTH_KEY);
    return null;
  }
}

function buildSession(authResponse) {
  return {
    token: authResponse.token,
    expiresAt: authResponse.expiresAt,
    user: authResponse.user,
    loggedInAt: Date.now(),
  };
}

function getNormalizedRoles(user) {
  if (!Array.isArray(user?.roles)) return [];
  return user.roles
    .map((role) => String(role ?? "").trim())
    .filter(Boolean);
}

function hasRole(user, roleName) {
  const target = String(roleName ?? "").toLowerCase();
  return getNormalizedRoles(user).some((role) => role.toLowerCase() === target);
}

function hasAdminRole(user) {
  return hasRole(user, "admin");
}

const listeners = new Set();
let expiryTimerId = null;
let verifyPromise = null;

function initialState() {
  const session = readStoredSession();
  return {
    session,
    isChecking: Boolean(session?.token),
  };
}

let storeState = initialState();

function notifyListeners() {
  for (const listener of listeners) {
    listener(storeState);
  }
}

function clearExpiryTimer() {
  if (expiryTimerId !== null) {
    clearTimeout(expiryTimerId);
    expiryTimerId = null;
  }
}

function scheduleExpiryTimer(session) {
  clearExpiryTimer();
  if (!session?.expiresAt) return;
  const remaining = session.expiresAt - Date.now();
  if (remaining <= 0) {
    clearAuthSession();
    return;
  }
  const delay = Math.min(remaining, MAX_TIMEOUT_MS);
  expiryTimerId = setTimeout(() => {
    if (isSessionExpired(storeState.session)) {
      clearAuthSession();
    } else {
      scheduleExpiryTimer(storeState.session);
    }
  }, delay);
}

export function clearAuthSession() {
  clearExpiryTimer();
  if (typeof window !== "undefined") {
    localStorage.removeItem(AUTH_KEY);
    sessionStorage.removeItem(ADMIN_SESSION_KEY);
  }
  storeState = { session: null, isChecking: false };
  notifyListeners();
}

export function saveAuthSession(authResponse) {
  if (!authResponse?.token || !authResponse?.user || typeof authResponse?.expiresAt !== "number") {
    throw new Error("Invalid authentication response from server.");
  }
  const session = buildSession(authResponse);
  if (typeof window !== "undefined") {
    localStorage.setItem(AUTH_KEY, JSON.stringify(session));
    sessionStorage.removeItem(ADMIN_SESSION_KEY);
  }
  storeState = { session, isChecking: false };
  scheduleExpiryTimer(session);
  notifyListeners();
  return session;
}

export async function verifyStoredSession({ baseUrl } = {}) {
  const activeToken = storeState.session?.token;
  if (!activeToken) return null;

  try {
    const freshUser = await getCurrentUser(activeToken, { skipUnauthorizedHandler: true, baseUrl });
    if (storeState.session?.token !== activeToken) return null;
    if (isSessionExpired(storeState.session)) {
      clearAuthSession();
      return null;
    }
    const updated = {
      ...storeState.session,
      user: freshUser,
    };
    if (typeof window !== "undefined") {
      localStorage.setItem(AUTH_KEY, JSON.stringify(updated));
    }
    storeState = { session: updated, isChecking: false };
    scheduleExpiryTimer(updated);
    notifyListeners();
    return updated;
  } catch (err) {
    if (storeState.session?.token !== activeToken) return null;
    if (err instanceof ApiError && (err.status === 401 || err.status === 403)) {
      clearAuthSession();
      return null;
    }
    if (isSessionExpired(storeState.session)) {
      clearAuthSession();
      return null;
    }
    storeState = { ...storeState, isChecking: false };
    notifyListeners();
    throw err;
  }
}

function ensureInitialVerification() {
  if (typeof window === "undefined") return;
  if (!storeState.isChecking || !storeState.session?.token || verifyPromise) return;

  verifyPromise = verifyStoredSession()
    .catch(() => {})
    .finally(() => {
      verifyPromise = null;
    });
}

setUnauthorizedHandler(() => {
  clearAuthSession();
});

if (typeof window !== "undefined") {
  if (storeState.session) {
    scheduleExpiryTimer(storeState.session);
    ensureInitialVerification();
  }

  window.addEventListener("storage", (event) => {
    if (event.key !== AUTH_KEY) return;
    const nextSession = readStoredSession();
    storeState = { session: nextSession, isChecking: false };
    if (nextSession) {
      scheduleExpiryTimer(nextSession);
    } else {
      clearExpiryTimer();
    }
    notifyListeners();
  });
}

export function useAuth() {
  const [state, setState] = useState(storeState);

  useEffect(() => {
    listeners.add(setState);
    setState(storeState);
    ensureInitialVerification();
    return () => {
      listeners.delete(setState);
    };
  }, []);

  async function login({ account, password }) {
    const authResponse = await loginRequest({ account, password });
    return saveAuthSession(authResponse);
  }

  async function register({ username, email, password, confirmPassword, terms }) {
    const authResponse = await registerRequest({
      username,
      email,
      password,
      confirmPassword,
      terms,
    });
    return saveAuthSession(authResponse);
  }

  function logout() {
    clearAuthSession();
  }

  function refreshUser() {
    return verifyStoredSession();
  }

  const session = state.session && !isSessionExpired(state.session) ? state.session : null;
  const user = session?.user ?? null;
  const roles = getNormalizedRoles(user);
  const isAdmin = hasAdminRole(user);
  const isInstructor = hasRole(user, "instructor");
  const isStudent = hasRole(user, "student");

  return {
    isLoggedIn: Boolean(session?.token && user),
    isChecking: state.isChecking,
    token: session?.token ?? null,
    expiresAt: session?.expiresAt ?? null,
    user,
    roles,
    account: user?.username ?? "",
    isAdmin,
    isInstructor,
    isStudent,
    canAuthorExams: isInstructor || isAdmin,
    login,
    register,
    logout,
    refreshUser,
  };
}
