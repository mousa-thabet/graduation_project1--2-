import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { STREAM_PLANS } from "../data/studyRooms.js";
import { useAuth } from "./useAuth.js";
import { isGuid } from "./useServerCommunities.js";
import {
  createStudyRoomRequest,
  endStudyRoomRequest,
  getStudyRoomByIdRequest,
  getStudyRoomMessagesRequest,
  getStudyRoomsRequest,
  joinStudyRoomRequest,
  leaveStudyRoomRequest,
  mapStudyRoomDto,
  mapStudyRoomMessageDto,
  mapStudyRoomParticipantDto,
  sendStudyRoomMessageRequest,
} from "../api/studyRooms.js";
import { extractStudyRoomError } from "../api/studyRoomErrors.js";

const NOTICE_TIME = 3500;

function stopStream(stream) {
  stream?.getTracks().forEach((track) => track.stop());
}

const INITIAL_STORE = {
  liveRooms: [],
  endedRooms: [],
  detailsById: {},
  messagesByRoomId: {},
  activeRoomId: null,
  isLoading: true,
  hasLoaded: false,
  error: null,
  isEndedLoading: false,
  endedLoaded: false,
  endedError: null,
  loadedForKey: null,
};

let store = { ...INITIAL_STORE };
let inFlightLive = null;
let inFlightEnded = null;
const inFlightDetails = new Map();
const inFlightMessages = new Map();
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

export function getStudyRoomsSnapshot() {
  return store;
}

export function resetStudyRoomsStore() {
  inFlightLive = null;
  inFlightEnded = null;
  inFlightDetails.clear();
  inFlightMessages.clear();
  store = { ...INITIAL_STORE };
  notify();
}

function mergeRoom(baseRoom, detail, messages) {
  const merged = detail ? { ...baseRoom, ...detail } : baseRoom;
  if (!merged) return null;
  return {
    ...merged,
    participants: detail?.participants ?? baseRoom?.participants ?? [],
    hasLoadedDetails: Boolean(detail?.hasLoadedDetails || baseRoom?.hasLoadedDetails),
    messages: Array.isArray(messages) ? messages : merged.messages ?? [],
  };
}

export async function fetchStudyRooms({
  page = 1,
  pageSize = 20,
  status = "Live",
  mineOnly = false,
  token,
  currentUserId,
  force = false,
  baseUrl,
} = {}) {
  if (!token) {
    setStore((current) => ({
      ...current,
      liveRooms: [],
      activeRoomId: null,
      isLoading: false,
      hasLoaded: true,
      error: null,
      loadedForKey: "__guest__",
    }));
    return [];
  }

  const tokenKey = `${currentUserId || "auth"}:${token}`;
  const isDefaultLive = status === "Live" && !mineOnly && page === 1;
  if (isDefaultLive && !force && store.hasLoaded && store.loadedForKey === tokenKey && !store.error) {
    return store.liveRooms;
  }
  if (isDefaultLive && inFlightLive) return inFlightLive;

  setStore((current) => ({
    ...current,
    isLoading: true,
    error: null,
  }));

  const req = getStudyRoomsRequest({ page, pageSize, status, mineOnly, token, baseUrl })
    .then((res) => {
      const rawItems = Array.isArray(res?.items) ? res.items : Array.isArray(res) ? res : [];
      const mapped = rawItems.map((dto) => mapStudyRoomDto(dto, { currentUserId })).filter(Boolean);

      if (isDefaultLive) {
        setStore((current) => {
          const autoActive =
            current.activeRoomId && mapped.some((r) => r.id === current.activeRoomId)
              ? current.activeRoomId
              : mapped.find((r) => r.isParticipant && r.isMine)?.id ??
                mapped.find((r) => r.isParticipant)?.id ??
                null;

          return {
            ...current,
            liveRooms: mapped,
            activeRoomId: autoActive,
            isLoading: false,
            hasLoaded: true,
            error: null,
            loadedForKey: tokenKey,
          };
        });
      }

      return mapped;
    })
    .catch((err) => {
      const mappedErr = extractStudyRoomError(err);
      setStore((current) => ({
        ...current,
        isLoading: false,
        hasLoaded: true,
        error: mappedErr,
        loadedForKey: tokenKey,
      }));
      throw err;
    })
    .finally(() => {
      if (isDefaultLive) inFlightLive = null;
    });

  if (isDefaultLive) inFlightLive = req;
  return req;
}

export async function fetchEndedStudyRooms({
  page = 1,
  pageSize = 20,
  token,
  currentUserId,
  force = false,
  baseUrl,
} = {}) {
  if (!token) {
    setStore((current) => ({
      ...current,
      endedRooms: [],
      isEndedLoading: false,
      endedLoaded: true,
      endedError: null,
    }));
    return [];
  }

  if (!force && store.endedLoaded && !store.endedError && store.loadedForKey?.endsWith(`:${token}`)) {
    return store.endedRooms;
  }
  if (inFlightEnded) return inFlightEnded;

  setStore((current) => ({
    ...current,
    isEndedLoading: true,
    endedError: null,
  }));

  inFlightEnded = getStudyRoomsRequest({ page, pageSize, status: "Ended", token, baseUrl })
    .then((res) => {
      const rawItems = Array.isArray(res?.items) ? res.items : Array.isArray(res) ? res : [];
      const mapped = rawItems.map((dto) => mapStudyRoomDto(dto, { currentUserId })).filter(Boolean);

      setStore((current) => ({
        ...current,
        endedRooms: mapped,
        isEndedLoading: false,
        endedLoaded: true,
        endedError: null,
      }));
      return mapped;
    })
    .catch((err) => {
      const mappedErr = extractStudyRoomError(err);
      setStore((current) => ({
        ...current,
        isEndedLoading: false,
        endedLoaded: true,
        endedError: mappedErr,
      }));
      throw err;
    })
    .finally(() => {
      inFlightEnded = null;
    });

  return inFlightEnded;
}

export async function fetchStudyRoomDetail(roomId, { token, currentUserId, force = false, baseUrl } = {}) {
  if (!token || !roomId || !isGuid(roomId)) return null;
  if (!force && store.detailsById[roomId]?.hasLoadedDetails) {
    return store.detailsById[roomId];
  }
  if (inFlightDetails.has(roomId)) return inFlightDetails.get(roomId);

  const req = getStudyRoomByIdRequest(roomId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapStudyRoomDto(dto, { currentUserId });
      if (!mapped) return null;

      setStore((current) => {
        const nextDetailsById = {
          ...current.detailsById,
          [roomId]: mapped,
        };
        const liveRooms = mapped.isLive
          ? current.liveRooms.some((r) => r.id === roomId)
            ? current.liveRooms.map((r) => (r.id === roomId ? mergeRoom(r, mapped, current.messagesByRoomId[roomId]) : r))
            : [mapped, ...current.liveRooms]
          : current.liveRooms.filter((r) => r.id !== roomId);

        const endedRooms = !mapped.isLive
          ? current.endedRooms.some((r) => r.id === roomId)
            ? current.endedRooms.map((r) => (r.id === roomId ? mergeRoom(r, mapped, current.messagesByRoomId[roomId]) : r))
            : [mapped, ...current.endedRooms]
          : current.endedRooms;

        return {
          ...current,
          liveRooms,
          endedRooms,
          detailsById: nextDetailsById,
          activeRoomId:
            !mapped.isLive && current.activeRoomId === roomId
              ? null
              : mapped.isLive && mapped.isParticipant && !current.activeRoomId
                ? roomId
                : current.activeRoomId,
        };
      });

      return mapped;
    })
    .finally(() => {
      inFlightDetails.delete(roomId);
    });

  inFlightDetails.set(roomId, req);
  return req;
}

export async function performCreateStudyRoom(
  { title, planId, focusMinutes, breakMinutes, isRecorded = false, isCameraEnabled = false, isMicrophoneEnabled = false },
  { token, currentUserId, baseUrl } = {},
) {
  const plan = STREAM_PLANS.find((item) => item.id === planId) ?? STREAM_PLANS[1] ?? STREAM_PLANS[0];
  const resolvedFocus = focusMinutes ?? plan.focus;
  const resolvedBreak = breakMinutes ?? plan.break;

  const dto = await createStudyRoomRequest(
    {
      title,
      focusMinutes: resolvedFocus,
      breakMinutes: resolvedBreak,
      isRecorded,
      isCameraEnabled,
      isMicrophoneEnabled,
    },
    { token, baseUrl },
  );
  const mapped = mapStudyRoomDto(dto, { currentUserId });
  if (!mapped) return null;

  setStore((current) => ({
    ...current,
    liveRooms: [mapped, ...current.liveRooms.filter((r) => r.id !== mapped.id)],
    detailsById: {
      ...current.detailsById,
      [mapped.id]: mapped,
    },
    messagesByRoomId: {
      ...current.messagesByRoomId,
      [mapped.id]: current.messagesByRoomId[mapped.id] ?? [],
    },
    activeRoomId: mapped.id,
  }));

  return mapped;
}

export async function performJoinStudyRoom(
  roomId,
  { isCameraEnabled = false, isMicrophoneEnabled = false } = {},
  { token, currentUserId, baseUrl } = {},
) {
  if (!roomId || !isGuid(roomId)) return null;
  const dto = await joinStudyRoomRequest(
    roomId,
    { isCameraEnabled, isMicrophoneEnabled },
    { token, baseUrl },
  );
  const participant = mapStudyRoomParticipantDto(dto);

  setStore((current) => {
    const existingDetail = current.detailsById[roomId];
    const patchParticipants = (list = []) => {
      if (!participant) return list;
      const exists = list.some((p) => p.id === participant.id);
      return exists ? list.map((p) => (p.id === participant.id ? participant : p)) : [...list, participant];
    };

    const nextDetailsById = existingDetail
      ? {
          ...current.detailsById,
          [roomId]: {
            ...existingDetail,
            isParticipant: true,
            myRole: participant?.role ?? existingDetail.myRole,
            participants: patchParticipants(existingDetail.participants),
            activeParticipantCount: Math.max(
              existingDetail.activeParticipantCount,
              patchParticipants(existingDetail.participants).length,
            ),
          },
        }
      : current.detailsById;

    return {
      ...current,
      activeRoomId: roomId,
      detailsById: nextDetailsById,
      liveRooms: current.liveRooms.map((r) =>
        r.id === roomId
          ? {
              ...r,
              isParticipant: true,
              myRole: participant?.role ?? r.myRole,
              activeParticipantCount: nextDetailsById[roomId]?.activeParticipantCount ?? r.activeParticipantCount,
              viewers: nextDetailsById[roomId]?.activeParticipantCount ?? r.viewers,
            }
          : r,
      ),
    };
  });

  await fetchStudyRoomDetail(roomId, { token, currentUserId, force: true, baseUrl }).catch(() => {});
  return participant;
}

export async function performLeaveStudyRoom(roomId, { token, currentUserId, baseUrl } = {}) {
  if (!roomId || !isGuid(roomId)) return { left: false };

  try {
    await leaveStudyRoomRequest(roomId, { token, baseUrl });
  } catch (err) {
    const info = extractStudyRoomError(err);
    if (info.code !== "notActiveParticipant" && info.code !== "notFound") {
      throw err;
    }
  }

  setStore((current) => {
    const existingDetail = current.detailsById[roomId];
    const filteredParticipants =
      existingDetail && currentUserId
        ? existingDetail.participants.filter(
            (p) => String(p.id).toLowerCase() !== String(currentUserId).toLowerCase(),
          )
        : existingDetail?.participants ?? [];

    const nextDetailsById = existingDetail
      ? {
          ...current.detailsById,
          [roomId]: {
            ...existingDetail,
            isParticipant: false,
            myRole: null,
            participants: filteredParticipants,
            activeParticipantCount: filteredParticipants.length,
          },
        }
      : current.detailsById;

    return {
      ...current,
      activeRoomId: current.activeRoomId === roomId ? null : current.activeRoomId,
      detailsById: nextDetailsById,
      liveRooms: current.liveRooms.map((r) =>
        r.id === roomId
          ? {
              ...r,
              isParticipant: false,
              myRole: null,
              activeParticipantCount: Math.max(0, r.activeParticipantCount - 1),
              viewers: Math.max(0, r.viewers - 1),
            }
          : r,
      ),
    };
  });

  return { left: true };
}

export async function performEndStudyRoom(roomId, { token, currentUserId, baseUrl } = {}) {
  if (!roomId || !isGuid(roomId)) return null;
  const dto = await endStudyRoomRequest(roomId, { token, baseUrl });
  const mapped = mapStudyRoomDto(dto, { currentUserId });
  if (!mapped) return null;

  setStore((current) => ({
    ...current,
    liveRooms: current.liveRooms.filter((r) => r.id !== roomId),
    endedRooms: [mapped, ...current.endedRooms.filter((r) => r.id !== roomId)],
    detailsById: {
      ...current.detailsById,
      [roomId]: mapped,
    },
    activeRoomId: current.activeRoomId === roomId ? null : current.activeRoomId,
  }));

  return mapped;
}

export async function fetchStudyRoomMessages(
  roomId,
  { page = 1, pageSize = 50, token, currentUserId, force = false, baseUrl } = {},
) {
  if (!token || !roomId || !isGuid(roomId)) return [];
  if (!force && page === 1 && Array.isArray(store.messagesByRoomId[roomId])) {
    return store.messagesByRoomId[roomId];
  }

  const cacheKey = `${roomId}:${page}`;
  if (inFlightMessages.has(cacheKey)) return inFlightMessages.get(cacheKey);

  const req = getStudyRoomMessagesRequest(roomId, { page, pageSize, token, baseUrl })
    .then((res) => {
      const rawItems = Array.isArray(res?.items) ? res.items : Array.isArray(res) ? res : [];
      // Backend returns newest-first (createdAtUtc DESC); reverse for chronological chat display
      const chronological = rawItems
        .map((dto) => mapStudyRoomMessageDto(dto, { currentUserId }))
        .filter(Boolean)
        .reverse();

      setStore((current) => {
        const existing = page === 1 ? [] : current.messagesByRoomId[roomId] ?? [];
        const mergedMap = new Map();
        for (const msg of [...chronological, ...existing]) {
          mergedMap.set(msg.id, msg);
        }
        const combined = [...mergedMap.values()].sort((a, b) => a.createdAt - b.createdAt);

        return {
          ...current,
          messagesByRoomId: {
            ...current.messagesByRoomId,
            [roomId]: combined,
          },
        };
      });

      return chronological;
    })
    .finally(() => {
      inFlightMessages.delete(cacheKey);
    });

  inFlightMessages.set(cacheKey, req);
  return req;
}

export async function performSendStudyRoomMessage(
  roomId,
  text,
  { token, currentUserId, baseUrl } = {},
) {
  if (!roomId || !isGuid(roomId)) return null;
  const dto = await sendStudyRoomMessageRequest(roomId, text, { token, baseUrl });
  const mapped = mapStudyRoomMessageDto(dto, { currentUserId });
  if (!mapped) return null;

  setStore((current) => {
    const prev = current.messagesByRoomId[roomId] ?? [];
    const exists = prev.some((m) => m.id === mapped.id);
    return {
      ...current,
      messagesByRoomId: {
        ...current.messagesByRoomId,
        [roomId]: exists ? prev : [...prev, mapped],
      },
    };
  });

  return mapped;
}

/**
 * غرف الدراسة والبثوث عبر AreaTk Backend (/api/study-rooms).
 */
export function useStreams() {
  const { token, user, isLoading: isAuthLoading } = useAuth();
  const currentUserId = user?.id ?? null;

  const [snapshot, setSnapshot] = useState(() => store);
  const [myMedia, setMyMedia] = useState({ mic: false, cam: false, stream: null });
  const [notices, setNotices] = useState([]);
  const timersRef = useRef([]);
  const streamRef = useRef(null);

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
    fetchStudyRooms({ token, currentUserId }).catch(() => {});
    fetchEndedStudyRooms({ token, currentUserId }).catch(() => {});
  }, [currentUserId, isAuthLoading, token]);

  useEffect(() => {
    const timers = timersRef.current;
    return () => {
      timers.forEach(clearTimeout);
      stopStream(streamRef.current);
    };
  }, []);

  function notify(key, values) {
    const id = crypto.randomUUID();
    setNotices((current) => [...current, { id, key, values }]);
    const t = setTimeout(() => {
      setNotices((current) => current.filter((item) => item.id !== id));
    }, NOTICE_TIME);
    timersRef.current.push(t);
  }

  function setMyStream(stream) {
    streamRef.current = stream;
    setMyMedia((current) => ({ ...current, stream }));
  }

  const rooms = useMemo(() => {
    return snapshot.liveRooms.map((room) =>
      mergeRoom(room, snapshot.detailsById[room.id], snapshot.messagesByRoomId[room.id]),
    );
  }, [snapshot.detailsById, snapshot.liveRooms, snapshot.messagesByRoomId]);

  const recordings = useMemo(() => {
    return snapshot.endedRooms.map((room) =>
      mergeRoom(room, snapshot.detailsById[room.id], snapshot.messagesByRoomId[room.id]),
    );
  }, [snapshot.detailsById, snapshot.endedRooms, snapshot.messagesByRoomId]);

  const activeRoom = useMemo(() => {
    const targetId = snapshot.activeRoomId;
    if (!targetId) return null;
    const fromLive = rooms.find((r) => r.id === targetId);
    if (fromLive) return fromLive;
    const detail = snapshot.detailsById[targetId];
    return detail?.isLive ? mergeRoom(detail, detail, snapshot.messagesByRoomId[targetId]) : null;
  }, [rooms, snapshot.activeRoomId, snapshot.detailsById, snapshot.messagesByRoomId]);

  const findRoom = useCallback(
    (roomId) => {
      if (!roomId) return null;
      const live = rooms.find((r) => r.id === roomId);
      if (live) return live;
      const ended = recordings.find((r) => r.id === roomId);
      if (ended) return ended;
      const detail = snapshot.detailsById[roomId];
      return detail ? mergeRoom(detail, detail, snapshot.messagesByRoomId[roomId]) : null;
    },
    [recordings, rooms, snapshot.detailsById, snapshot.messagesByRoomId],
  );

  const reload = useCallback(() => {
    return Promise.all([
      fetchStudyRooms({ token, currentUserId, force: true }),
      fetchEndedStudyRooms({ token, currentUserId, force: true }),
    ]);
  }, [currentUserId, token]);

  const loadRoomDetail = useCallback(
    (roomId, { force = false } = {}) =>
      fetchStudyRoomDetail(roomId, { token, currentUserId, force }),
    [currentUserId, token],
  );

  const loadMessages = useCallback(
    (roomId, { page = 1, pageSize = 50, force = false } = {}) =>
      fetchStudyRoomMessages(roomId, { page, pageSize, token, currentUserId, force }),
    [currentUserId, token],
  );

  const join = useCallback(
    async (roomId, options = {}) => {
      const currentActive = store.activeRoomId;
      if (currentActive && currentActive !== roomId) {
        const currentRoom =
          store.detailsById[currentActive] ?? store.liveRooms.find((r) => r.id === currentActive);
        if (currentRoom && !currentRoom.isMine) {
          await performLeaveStudyRoom(currentActive, { token, currentUserId }).catch(() => {});
        }
      }

      const participant = await performJoinStudyRoom(roomId, options, { token, currentUserId });
      await fetchStudyRoomMessages(roomId, { token, currentUserId, force: true }).catch(() => {});
      return participant;
    },
    [currentUserId, token],
  );

  const leave = useCallback(
    async (targetRoomId) => {
      const id = targetRoomId || store.activeRoomId;
      if (!id) return { left: false };
      stopStream(streamRef.current);
      setMyStream(null);
      setMyMedia({ mic: false, cam: false, stream: null });
      return performLeaveStudyRoom(id, { token, currentUserId });
    },
    [currentUserId, token],
  );

  const goLive = useCallback(
    async ({ title, planId, isRecorded, stream }) => {
      const isCameraEnabled = Boolean(stream?.getVideoTracks().length);
      const isMicrophoneEnabled = Boolean(stream?.getAudioTracks().length);

      const created = await performCreateStudyRoom(
        { title, planId, isRecorded, isCameraEnabled, isMicrophoneEnabled },
        { token, currentUserId },
      );

      setMyStream(stream ?? null);
      setMyMedia({
        stream: stream ?? null,
        cam: isCameraEnabled,
        mic: isMicrophoneEnabled,
      });

      return created?.id ?? null;
    },
    [currentUserId, token],
  );

  const endStream = useCallback(
    async (targetRoomId) => {
      const id = targetRoomId || store.activeRoomId;
      if (!id) return null;
      const ended = await performEndStudyRoom(id, { token, currentUserId });
      stopStream(streamRef.current);
      setMyStream(null);
      setMyMedia({ mic: false, cam: false, stream: null });
      return ended?.id ?? null;
    },
    [currentUserId, token],
  );

  const toggleCam = useCallback(async () => {
    const videoTrack = streamRef.current?.getVideoTracks()[0];
    const nextCam = !myMedia.cam;

    if (!nextCam) {
      if (activeRoom?.isMine) {
        if (videoTrack) videoTrack.enabled = false;
      } else {
        stopStream(streamRef.current);
        setMyStream(null);
      }
      setMyMedia((current) => ({ ...current, cam: false }));
    } else {
      if (videoTrack && videoTrack.readyState === "live") {
        videoTrack.enabled = true;
      } else {
        const stream = await navigator.mediaDevices.getUserMedia({ video: true });
        setMyStream(stream);
      }
      setMyMedia((current) => ({ ...current, cam: true }));
    }

    if (store.activeRoomId) {
      await performJoinStudyRoom(
        store.activeRoomId,
        { isCameraEnabled: nextCam, isMicrophoneEnabled: myMedia.mic },
        { token, currentUserId },
      ).catch(() => {});
    }
  }, [activeRoom?.isMine, currentUserId, myMedia.cam, myMedia.mic, token]);

  const toggleMic = useCallback(async () => {
    const audioTrack = streamRef.current?.getAudioTracks()[0];
    const nextMic = !myMedia.mic;
    if (audioTrack) audioTrack.enabled = nextMic;
    setMyMedia((current) => ({ ...current, mic: nextMic }));

    if (store.activeRoomId) {
      await performJoinStudyRoom(
        store.activeRoomId,
        { isCameraEnabled: myMedia.cam, isMicrophoneEnabled: nextMic },
        { token, currentUserId },
      ).catch(() => {});
    }
  }, [currentUserId, myMedia.cam, myMedia.mic, token]);

  const sendMessage = useCallback(
    (roomIdOrText, maybeText) => {
      const targetId = maybeText !== undefined ? roomIdOrText : store.activeRoomId;
      const text = maybeText !== undefined ? maybeText : roomIdOrText;
      return performSendStudyRoomMessage(targetId, text, { token, currentUserId });
    },
    [currentUserId, token],
  );

  return {
    rooms,
    recordings,
    activeRoom,
    myMedia,
    notices,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    isEndedLoading: snapshot.isEndedLoading,
    endedLoaded: snapshot.endedLoaded,
    endedError: snapshot.endedError,
    isReplayPlaybackSupported: false,
    notify,
    findRoom,
    reload,
    loadRoomDetail,
    loadMessages,
    join,
    leave,
    goLive,
    endStream,
    toggleCam,
    toggleMic,
    sendMessage,
  };
}
