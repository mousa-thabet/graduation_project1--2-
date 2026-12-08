import { useCallback, useEffect, useState } from "react";
import { useAuth } from "./useAuth.js";
import { isGuid } from "./useServerCommunities.js";
import {
  getNotificationByIdRequest,
  getNotificationsRequest,
  getUnreadNotificationCountRequest,
  mapNotificationDto,
  markAllNotificationsReadRequest,
  markNotificationReadRequest,
} from "../api/notifications.js";
import { extractNotificationError } from "../api/notificationErrors.js";

const UNREAD_POLL_MS = 30000;

const INITIAL_STORE = {
  notifications: [],
  unreadCount: 0,
  page: 1,
  pageSize: 20,
  totalCount: 0,
  totalPages: 0,
  hasNextPage: false,
  sectionFilter: "all",
  unreadOnly: false,
  isLoading: true,
  isLoadingMore: false,
  hasLoaded: false,
  error: null,
  loadedForToken: null,
};

let store = { ...INITIAL_STORE };
let inFlightList = null;
let inFlightUnread = null;
const listeners = new Set();

function notify() {
  for (const listener of listeners) {
    listener(store);
  }
}

function setStore(updater) {
  store = typeof updater === "function" ? updater(store) : { ...store, ...updater };
  notify();
}

export function getNotificationsSnapshot() {
  return store;
}

export function resetNotificationsStore() {
  inFlightList = null;
  inFlightUnread = null;
  store = { ...INITIAL_STORE };
  notify();
}

export async function fetchUnreadNotificationCount({ token, baseUrl } = {}) {
  if (!token) {
    setStore((current) => ({ ...current, unreadCount: 0 }));
    return 0;
  }
  if (inFlightUnread) return inFlightUnread;

  inFlightUnread = getUnreadNotificationCountRequest({ token, baseUrl })
    .then((res) => {
      const count = Number(res?.unreadCount ?? 0);
      setStore((current) => ({ ...current, unreadCount: count }));
      return count;
    })
    .finally(() => {
      inFlightUnread = null;
    });

  return inFlightUnread;
}

export async function fetchNotifications({
  page = 1,
  pageSize = 20,
  section = store.sectionFilter,
  unreadOnly = store.unreadOnly,
  append = false,
  token,
  force = false,
  baseUrl,
} = {}) {
  if (!token) {
    setStore({
      ...INITIAL_STORE,
      isLoading: false,
      hasLoaded: true,
      loadedForToken: "__guest__",
    });
    return [];
  }

  const normalizedSection = section || "all";
  const normalizedUnreadOnly = Boolean(unreadOnly);
  const filterChanged =
    normalizedSection !== store.sectionFilter || normalizedUnreadOnly !== store.unreadOnly;

  if (
    !append &&
    !force &&
    !filterChanged &&
    store.hasLoaded &&
    store.loadedForToken === token &&
    !store.error &&
    page === 1
  ) {
    return store.notifications;
  }

  if (inFlightList && !append && !force && !filterChanged) return inFlightList;

  setStore((current) => ({
    ...current,
    sectionFilter: normalizedSection,
    unreadOnly: normalizedUnreadOnly,
    isLoading: !append,
    isLoadingMore: append,
    error: null,
  }));

  const req = getNotificationsRequest({
    page,
    pageSize,
    section: normalizedSection === "all" ? undefined : normalizedSection,
    unreadOnly: normalizedUnreadOnly ? true : undefined,
    token,
    baseUrl,
  })
    .then((res) => {
      const rawItems = Array.isArray(res?.items) ? res.items : Array.isArray(res) ? res : [];
      const mapped = rawItems.map(mapNotificationDto).filter(Boolean);

      setStore((current) => {
        let nextList = mapped;
        if (append) {
          const seen = new Set(current.notifications.map((n) => n.id));
          nextList = [...current.notifications, ...mapped.filter((n) => !seen.has(n.id))];
        }
        return {
          ...current,
          notifications: nextList,
          page: Number(res?.page ?? page),
          pageSize: Number(res?.pageSize ?? pageSize),
          totalCount: Number(res?.totalCount ?? nextList.length),
          totalPages: Number(res?.totalPages ?? 1),
          hasNextPage: Boolean(res?.hasNextPage),
          isLoading: false,
          isLoadingMore: false,
          hasLoaded: true,
          error: null,
          loadedForToken: token,
        };
      });

      return mapped;
    })
    .catch((err) => {
      const mappedErr = extractNotificationError(err);
      setStore((current) => ({
        ...current,
        isLoading: false,
        isLoadingMore: false,
        hasLoaded: true,
        error: mappedErr,
        loadedForToken: token,
      }));
      throw err;
    })
    .finally(() => {
      if (!append) inFlightList = null;
    });

  if (!append) inFlightList = req;
  return req;
}

export async function fetchNotificationById(notificationId, { token, baseUrl } = {}) {
  if (!token || !notificationId || !isGuid(notificationId)) return null;
  const dto = await getNotificationByIdRequest(notificationId, { token, baseUrl });
  const mapped = mapNotificationDto(dto);
  if (!mapped) return null;

  setStore((current) => ({
    ...current,
    notifications: current.notifications.some((n) => n.id === mapped.id)
      ? current.notifications.map((n) => (n.id === mapped.id ? mapped : n))
      : current.notifications,
  }));
  return mapped;
}

export async function performMarkNotificationRead(notificationId, { token, baseUrl } = {}) {
  if (!token || !notificationId || !isGuid(notificationId)) return null;
  const existing = store.notifications.find((n) => n.id === notificationId);
  const wasUnread = existing ? !existing.isRead : true;

  const dto = await markNotificationReadRequest(notificationId, { token, baseUrl });
  const mapped = mapNotificationDto(dto);

  setStore((current) => ({
    ...current,
    notifications: current.notifications.map((item) =>
      item.id === notificationId
        ? mapped ?? { ...item, isRead: true, readAtUtc: new Date().toISOString() }
        : item,
    ),
    unreadCount: wasUnread ? Math.max(0, current.unreadCount - 1) : current.unreadCount,
  }));

  await fetchUnreadNotificationCount({ token, baseUrl }).catch(() => {});
  return mapped;
}

export async function performMarkAllNotificationsRead({ section, token, baseUrl } = {}) {
  if (!token) return null;
  const targetSection = section && section !== "all" ? section : undefined;
  const res = await markAllNotificationsReadRequest({ section: targetSection, token, baseUrl });
  const readAtUtc = res?.readAtUtc ?? new Date().toISOString();
  const markedCount = Number(res?.markedCount ?? 0);

  setStore((current) => ({
    ...current,
    notifications: current.notifications.map((item) => {
      if (targetSection && item.section !== targetSection.toLowerCase()) return item;
      return { ...item, isRead: true, readAtUtc: item.readAtUtc ?? readAtUtc };
    }),
    unreadCount: !targetSection ? 0 : Math.max(0, current.unreadCount - markedCount),
  }));

  await fetchUnreadNotificationCount({ token, baseUrl }).catch(() => {});
  return res;
}

/**
 * الإشعارات الفعلية من AreaTk Backend (/api/notifications).
 */
export function useNotifications() {
  const { token, isLoading: isAuthLoading } = useAuth();
  const [snapshot, setSnapshot] = useState(() => store);

  useEffect(() => {
    const listener = (next) => setSnapshot(next);
    listeners.add(listener);
    setSnapshot(store);
    return () => {
      listeners.delete(listener);
    };
  }, []);

  useEffect(() => {
    if (isAuthLoading) return;
    fetchNotifications({ token }).catch(() => {});
    if (token) fetchUnreadNotificationCount({ token }).catch(() => {});
  }, [isAuthLoading, token]);

  useEffect(() => {
    if (isAuthLoading || !token) return undefined;
    const interval = setInterval(() => {
      fetchUnreadNotificationCount({ token }).catch(() => {});
    }, UNREAD_POLL_MS);
    return () => clearInterval(interval);
  }, [isAuthLoading, token]);

  const setFilters = useCallback(
    ({ section, unreadOnly } = {}) => {
      return fetchNotifications({
        page: 1,
        section: section ?? store.sectionFilter,
        unreadOnly: unreadOnly ?? store.unreadOnly,
        token,
        force: true,
      });
    },
    [token],
  );

  const reload = useCallback(() => {
    return Promise.all([
      fetchNotifications({
        page: 1,
        section: store.sectionFilter,
        unreadOnly: store.unreadOnly,
        token,
        force: true,
      }),
      fetchUnreadNotificationCount({ token }),
    ]);
  }, [token]);

  const loadMore = useCallback(() => {
    if (snapshot.isLoading || snapshot.isLoadingMore || !snapshot.hasNextPage) {
      return Promise.resolve([]);
    }
    return fetchNotifications({
      page: snapshot.page + 1,
      pageSize: snapshot.pageSize,
      section: snapshot.sectionFilter,
      unreadOnly: snapshot.unreadOnly,
      append: true,
      token,
      force: true,
    });
  }, [
    snapshot.hasNextPage,
    snapshot.isLoading,
    snapshot.isLoadingMore,
    snapshot.page,
    snapshot.pageSize,
    snapshot.sectionFilter,
    snapshot.unreadOnly,
    token,
  ]);

  const markRead = useCallback(
    (id) => performMarkNotificationRead(id, { token }),
    [token],
  );

  const markAllRead = useCallback(
    (section) => performMarkAllNotificationsRead({ section, token }),
    [token],
  );

  const getById = useCallback(
    (id) => fetchNotificationById(id, { token }),
    [token],
  );

  return {
    notifications: snapshot.notifications,
    unreadCount: snapshot.unreadCount,
    page: snapshot.page,
    totalCount: snapshot.totalCount,
    totalPages: snapshot.totalPages,
    hasNextPage: snapshot.hasNextPage,
    sectionFilter: snapshot.sectionFilter,
    unreadOnly: snapshot.unreadOnly,
    isLoading: snapshot.isLoading,
    isLoadingMore: snapshot.isLoadingMore,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    isDeleteSupported: false,
    setFilters,
    loadMore,
    reload,
    markRead,
    markAllRead,
    getById,
    // إبقاء الدالة كـ no-op حتى لا تتأثر الأقسام غير المربوطة بالخادم دون خلط إشعارات وهمية
    receive: () => {},
  };
}
