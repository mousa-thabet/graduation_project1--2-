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

function hasAdminRole(user) {
  return Boolean(
    Array.isArray(user?.roles) &&
      user.roles.some((role) => String(role).toLowerCase() === "admin"),
  );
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

function ensureInitialVerification() {
  if (typeof window === "undefined") return;
  if (!storeState.isChecking || !storeState.session?.token || verifyPromise) return;

  const tokenToCheck = storeState.session.token;
  verifyPromise = getCurrentUser(tokenToCheck, { skipUnauthorizedHandler: true })
    .then((freshUser) => {
      if (storeState.session?.token !== tokenToCheck) return;
      if (isSessionExpired(storeState.session)) {
        clearAuthSession();
        return;
      }
      const updated = {
        ...storeState.session,
        user: freshUser,
      };
      localStorage.setItem(AUTH_KEY, JSON.stringify(updated));
      storeState = { session: updated, isChecking: false };
      scheduleExpiryTimer(updated);
      notifyListeners();
    })
    .catch((err) => {
      if (storeState.session?.token !== tokenToCheck) return;
      if (err instanceof ApiError && (err.status === 401 || err.status === 403)) {
        clearAuthSession();
        return;
      }
      if (isSessionExpired(storeState.session)) {
        clearAuthSession();
        return;
      }
      storeState = { ...storeState, isChecking: false };
      notifyListeners();
    })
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

  const session = state.session && !isSessionExpired(state.session) ? state.session : null;

  return {
    isLoggedIn: Boolean(session?.token && session?.user),
    isChecking: state.isChecking,
    token: session?.token ?? null,
    expiresAt: session?.expiresAt ?? null,
    user: session?.user ?? null,
    account: session?.user?.username ?? "",
    isAdmin: hasAdminRole(session?.user),
    login,
    register,
    logout,
  };
}
