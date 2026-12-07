import { useCallback, useEffect, useState } from "react";
import { ApiError } from "../api/client.js";
import { isGuid } from "../api/media.js";
import { extractProfileError } from "../api/profileErrors.js";
import { getPublicUserProfileRequest } from "../api/users.js";
import { useAuth } from "./useAuth.js";

/**
 * جلب الملف العام لمستخدم عبر GET /api/users/{userId}.
 * يحترم قواعد الخصوصية والحظر من الخادم (يرجع 404 للمحذوف أو المحظور).
 */
export function usePublicProfile(userId, { enabled = true } = {}) {
  const { token } = useAuth();
  const [reloadTick, setReloadTick] = useState(0);
  const [state, setState] = useState({
    userId: null,
    data: null,
    isLoading: false,
    isNotFound: false,
    error: null,
  });

  const validGuid = Boolean(enabled && userId && isGuid(userId));

  useEffect(() => {
    if (!enabled || !userId || !validGuid) {
      return undefined;
    }

    const controller = new AbortController();
    setState({
      userId,
      data: null,
      isLoading: true,
      isNotFound: false,
      error: null,
    });

    getPublicUserProfileRequest(userId, token, { signal: controller.signal })
      .then((data) => {
        if (controller.signal.aborted) return;
        setState({
          userId,
          data,
          isLoading: false,
          isNotFound: false,
          error: null,
        });
      })
      .catch((err) => {
        if (controller.signal.aborted) return;
        if (err instanceof ApiError && err.status === 404) {
          setState({
            userId,
            data: null,
            isLoading: false,
            isNotFound: true,
            error: null,
          });
          return;
        }
        setState({
          userId,
          data: null,
          isLoading: false,
          isNotFound: false,
          error: extractProfileError(err),
        });
      });

    return () => {
      controller.abort();
    };
  }, [enabled, userId, validGuid, token, reloadTick]);

  const reload = useCallback(() => {
    setReloadTick((n) => n + 1);
  }, []);

  if (!enabled || !userId) {
    return { data: null, isLoading: false, isNotFound: false, error: null, reload };
  }

  if (!validGuid) {
    return { data: null, isLoading: false, isNotFound: true, error: null, reload };
  }

  const isCurrent = state.userId === userId;
  return {
    data: isCurrent ? state.data : null,
    isLoading: isCurrent ? state.isLoading : true,
    isNotFound: isCurrent ? state.isNotFound : false,
    error: isCurrent ? state.error : null,
    reload,
  };
}
