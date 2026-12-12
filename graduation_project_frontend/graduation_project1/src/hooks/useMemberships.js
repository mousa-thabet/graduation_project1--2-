import { useCallback, useEffect, useMemo, useState } from "react";
import { GENERAL_ID } from "../data/communities.js";
import { useAuth } from "./useAuth.js";
import {
  adjustServerCommunityMemberCount,
  isGuid,
  useServerCommunities,
} from "./useServerCommunities.js";
import {
  getBranchMembersRequest,
  getCommunityMembersRequest,
  getMyBranchMembershipsRequest,
  getMyCommunityMembershipsRequest,
  joinBranchRequest,
  joinCommunityRequest,
  leaveBranchRequest,
  leaveCommunityRequest,
  mapMemberDto,
  mapMembershipCommunityDto,
} from "../api/communities.js";
import { extractCommunityError } from "../api/communityErrors.js";
import { runAbortableEffect } from "../utils/abortableEffect.js";

const ONBOARDED_KEY_PREFIX = "areatk-community-onboarded:";

function getOnboardedKey(userId) {
  return userId ? `${ONBOARDED_KEY_PREFIX}${userId}` : "";
}

function readOnboardedFlag(userId) {
  if (!userId || typeof localStorage === "undefined") return false;
  try {
    return localStorage.getItem(getOnboardedKey(userId)) === "yes";
  } catch {
    return false;
  }
}

function writeOnboardedFlag(userId) {
  if (!userId || typeof localStorage === "undefined") return;
  try {
    localStorage.setItem(getOnboardedKey(userId), "yes");
  } catch {
    // تجاهل امتلاء التخزين
  }
}

const INITIAL_STORE = {
  onboarded: false,
  communities: [],
  branches: {},
  communityMemberships: [],
  branchMemberships: [],
  isLoading: true,
  hasLoaded: false,
  error: null,
  loadedForUserKey: null,
};

let store = { ...INITIAL_STORE };
let inFlightMemberships = null;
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

export function getMembershipsSnapshot() {
  return store;
}

export function resetMembershipsStore() {
  inFlightMemberships = null;
  store = { ...INITIAL_STORE };
  notify();
}

function buildBranchesMap(branchMemberships) {
  const map = {};
  for (const item of branchMemberships) {
    if (!item?.communityId || !item?.branchId) continue;
    if (!map[item.communityId]) map[item.communityId] = [];
    if (!map[item.communityId].includes(item.branchId)) {
      map[item.communityId].push(item.branchId);
    }
  }
  return map;
}

export async function fetchMyMemberships({ token, userId, force = false, baseUrl } = {}) {
  if (!token) {
    setStore({
      ...INITIAL_STORE,
      isLoading: false,
      hasLoaded: true,
      loadedForUserKey: "__guest__",
    });
    return store;
  }

  const userKey = `${userId || "auth"}:${token}`;
  if (!force && store.hasLoaded && store.loadedForUserKey === userKey && !store.error) {
    return store;
  }
  if (inFlightMemberships) return inFlightMemberships;

  setStore((current) => ({
    ...current,
    isLoading: true,
    error: null,
  }));

  inFlightMemberships = Promise.all([
    getMyCommunityMembershipsRequest({ token, baseUrl }),
    getMyBranchMembershipsRequest(undefined, { token, baseUrl }),
  ])
    .then(([communityList, branchList]) => {
      const communityMemberships = Array.isArray(communityList) ? communityList : [];
      const branchMemberships = Array.isArray(branchList) ? branchList : [];
      const communities = communityMemberships.map((m) => m.communityId).filter(Boolean);
      const branches = buildBranchesMap(branchMemberships);
      const hasServerMemberships = communities.length > 0;
      if (hasServerMemberships && userId) {
        writeOnboardedFlag(userId);
      }

      const next = {
        onboarded: hasServerMemberships || readOnboardedFlag(userId),
        communities,
        branches,
        communityMemberships,
        branchMemberships,
        isLoading: false,
        hasLoaded: true,
        error: null,
        loadedForUserKey: userKey,
      };
      setStore(next);
      return next;
    })
    .catch((err) => {
      const mappedErr = extractCommunityError(err);
      setStore((current) => ({
        ...current,
        isLoading: false,
        hasLoaded: true,
        error: mappedErr,
        loadedForUserKey: userKey,
      }));
      throw err;
    })
    .finally(() => {
      inFlightMemberships = null;
    });

  return inFlightMemberships;
}

export async function performJoinCommunity(communityId, { token, userId, baseUrl } = {}) {
  let response = null;
  try {
    response = await joinCommunityRequest(communityId, { token, baseUrl });
  } catch (err) {
    const info = extractCommunityError(err);
    if (info.code === "alreadyMember") {
      await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
      return { alreadyMember: true };
    }
    throw err;
  }

  const wasJoined = store.communities.includes(communityId);
  if (userId) writeOnboardedFlag(userId);
  setStore((current) => ({
    ...current,
    onboarded: true,
    communities: current.communities.includes(communityId)
      ? current.communities
      : [...current.communities, communityId],
    communityMemberships: response && !current.communityMemberships.some((m) => m.communityId === communityId)
      ? [
          ...current.communityMemberships,
          {
            membershipId: response.membershipId,
            communityId: response.communityId,
            nameAr: response.communityNameAr,
            nameEn: response.communityNameEn,
            joinedBranchCount: 0,
            joinedAtUtc: response.joinedAtUtc,
          },
        ]
      : current.communityMemberships,
  }));

  if (!wasJoined) {
    adjustServerCommunityMemberCount(communityId, 1);
  }
  await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
  return response;
}

export async function performLeaveCommunity(communityId, { token, userId, baseUrl } = {}) {
  try {
    await leaveCommunityRequest(communityId, { token, baseUrl });
  } catch (err) {
    const info = extractCommunityError(err);
    if (info.code === "notMember") {
      await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
      return { alreadyLeft: true };
    }
    throw err;
  }

  const wasJoined = store.communities.includes(communityId);
  setStore((current) => {
    const nextBranches = { ...current.branches };
    delete nextBranches[communityId];
    return {
      ...current,
      communities: current.communities.filter((id) => id !== communityId),
      branches: nextBranches,
      communityMemberships: current.communityMemberships.filter((m) => m.communityId !== communityId),
      branchMemberships: current.branchMemberships.filter((m) => m.communityId !== communityId),
    };
  });

  if (wasJoined) {
    adjustServerCommunityMemberCount(communityId, -1);
  }
  await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
  return { left: true };
}

export async function performJoinBranch(branchId, communityIdHint, { token, userId, baseUrl } = {}) {
  let response = null;
  try {
    response = await joinBranchRequest(branchId, { token, baseUrl });
  } catch (err) {
    const info = extractCommunityError(err);
    if (info.code === "alreadyMember") {
      await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
      return { alreadyMember: true };
    }
    throw err;
  }

  const resolvedCommunityId = response?.communityId || communityIdHint;
  const wasCommunityJoined = resolvedCommunityId ? store.communities.includes(resolvedCommunityId) : false;
  const wasBranchJoined = resolvedCommunityId
    ? (store.branches[resolvedCommunityId] ?? []).includes(branchId)
    : false;

  if (userId) writeOnboardedFlag(userId);
  setStore((current) => {
    const nextCommunities =
      resolvedCommunityId && !current.communities.includes(resolvedCommunityId)
        ? [...current.communities, resolvedCommunityId]
        : current.communities;
    const prevCommunityBranches = resolvedCommunityId ? current.branches[resolvedCommunityId] ?? [] : [];
    const nextBranches = resolvedCommunityId
      ? {
          ...current.branches,
          [resolvedCommunityId]: prevCommunityBranches.includes(branchId)
            ? prevCommunityBranches
            : [...prevCommunityBranches, branchId],
        }
      : current.branches;

    return {
      ...current,
      onboarded: true,
      communities: nextCommunities,
      branches: nextBranches,
    };
  });

  if (resolvedCommunityId) {
    adjustServerCommunityMemberCount(
      resolvedCommunityId,
      response?.autoJoinedCommunity && !wasCommunityJoined ? 1 : 0,
      branchId,
      wasBranchJoined ? 0 : 1,
    );
  }
  await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
  return response;
}

export async function performLeaveBranch(branchId, communityIdHint, { token, userId, baseUrl } = {}) {
  try {
    await leaveBranchRequest(branchId, { token, baseUrl });
  } catch (err) {
    const info = extractCommunityError(err);
    if (info.code === "notMember") {
      await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
      return { alreadyLeft: true };
    }
    throw err;
  }

  setStore((current) => {
    const nextBranches = { ...current.branches };
    if (communityIdHint && nextBranches[communityIdHint]) {
      nextBranches[communityIdHint] = nextBranches[communityIdHint].filter((id) => id !== branchId);
    } else {
      for (const key of Object.keys(nextBranches)) {
        nextBranches[key] = nextBranches[key].filter((id) => id !== branchId);
      }
    }
    return {
      ...current,
      branches: nextBranches,
      branchMemberships: current.branchMemberships.filter((m) => m.branchId !== branchId),
    };
  });

  if (communityIdHint) {
    adjustServerCommunityMemberCount(communityIdHint, 0, branchId, -1);
  }
  await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
  return { left: true };
}

export async function performSetCommunityBranches(
  communityId,
  nextBranchIds = [],
  { token, userId, baseUrl } = {},
) {
  const desired = [...new Set((nextBranchIds || []).filter(Boolean))];
  const currentBranches = store.branches[communityId] ?? [];

  if (!store.communities.includes(communityId)) {
    await performJoinCommunity(communityId, { token, userId, baseUrl });
  }

  const toAdd = desired.filter((id) => !currentBranches.includes(id));
  const toRemove = currentBranches.filter((id) => !desired.includes(id));

  for (const branchId of toAdd) {
    try {
      await joinBranchRequest(branchId, { token, baseUrl });
    } catch (err) {
      if (extractCommunityError(err).code !== "alreadyMember") throw err;
    }
  }

  for (const branchId of toRemove) {
    try {
      await leaveBranchRequest(branchId, { token, baseUrl });
    } catch (err) {
      const code = extractCommunityError(err).code;
      if (code !== "notMember" && code !== "notFound") throw err;
    }
  }

  await fetchMyMemberships({ token, userId, force: true, baseUrl });
  return { added: toAdd, removed: toRemove };
}

export async function performCompleteOnboarding(
  communityIds = [],
  branchesByCommunity = {},
  { token, userId, baseUrl } = {},
) {
  const uniqueCommunities = [...new Set((communityIds || []).filter(Boolean))];

  for (const communityId of uniqueCommunities) {
    if (store.communities.includes(communityId)) continue;
    try {
      await joinCommunityRequest(communityId, { token, baseUrl });
    } catch (err) {
      if (extractCommunityError(err).code !== "alreadyMember") throw err;
    }
  }

  const allBranchIds = [];
  if (Array.isArray(branchesByCommunity)) {
    // دعم الشكل القديم احتياطًا لو مُرّر كمصفوفة
    for (const item of branchesByCommunity) {
      const parts = String(item).split("/");
      allBranchIds.push(parts[1] || parts[0]);
    }
  } else if (branchesByCommunity && typeof branchesByCommunity === "object") {
    for (const list of Object.values(branchesByCommunity)) {
      if (Array.isArray(list)) {
        for (const branchId of list) {
          if (branchId) allBranchIds.push(branchId);
        }
      }
    }
  }

  for (const branchId of new Set(allBranchIds)) {
    try {
      await joinBranchRequest(branchId, { token, baseUrl });
    } catch (err) {
      if (extractCommunityError(err).code !== "alreadyMember") throw err;
    }
  }

  if (userId) writeOnboardedFlag(userId);
  setStore((current) => ({ ...current, onboarded: true }));
  await fetchMyMemberships({ token, userId, force: true, baseUrl }).catch(() => {});
  return { onboarded: true };
}

/**
 * عضويات المجتمعات والفروع من AreaTk Backend.
 */
export function useMemberships() {
  const { token, user, isLoading: isAuthLoading } = useAuth();
  const serverCommunities = useServerCommunities();
  const [snapshot, setSnapshot] = useState(() => store);
  const [mutatingIds, setMutatingIds] = useState({});
  const [actionError, setActionError] = useState(null);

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
    fetchMyMemberships({ token, userId: user?.id }).catch(() => {});
  }, [isAuthLoading, token, user?.id]);

  const reload = useCallback(() => {
    return fetchMyMemberships({ token, userId: user?.id, force: true });
  }, [token, user?.id]);

  const isJoined = useCallback(
    (communityId) => snapshot.communities.includes(communityId),
    [snapshot.communities],
  );

  const joinedBranchesOf = useCallback(
    (communityId) => snapshot.branches[communityId] ?? [],
    [snapshot.branches],
  );

  const isBranchJoined = useCallback(
    (communityId, branchId) => (snapshot.branches[communityId] ?? []).includes(branchId),
    [snapshot.branches],
  );

  const myCommunities = useMemo(() => {
    return snapshot.communities
      .map((communityId) => {
        const fromCatalog = serverCommunities.communities.find((c) => c.id === communityId);
        if (fromCatalog) return fromCatalog;
        const membership = snapshot.communityMemberships.find((m) => m.communityId === communityId);
        return membership ? mapMembershipCommunityDto(membership) : null;
      })
      .filter(Boolean);
  }, [serverCommunities.communities, snapshot.communities, snapshot.communityMemberships]);

  const generalCommunityId = useMemo(
    () => serverCommunities.communities.find((c) => c.isGeneral)?.id ?? null,
    [serverCommunities.communities],
  );

  const isInFeed = useCallback(
    (communityId, branchId) => {
      if (!communityId) return false;
      const effectiveCommunityId =
        communityId === GENERAL_ID && generalCommunityId ? generalCommunityId : communityId;

      if (!snapshot.communities.includes(effectiveCommunityId)) return false;

      const joined = snapshot.branches[effectiveCommunityId] ?? [];
      if (joined.length === 0 || !branchId) return true;
      return joined.includes(branchId);
    },
    [generalCommunityId, snapshot.branches, snapshot.communities],
  );

  const isInMyCommunities = useCallback(
    (item) => {
      if (!item?.communityId) return false;
      if (isGuid(item.communityId)) {
        return isInFeed(item.communityId, item.branchId);
      }
      // للبيانات الثابتة القديمة (مثل الدورات والامتحانات قبل ربطها بالخادم)
      if (isInFeed(item.communityId, item.branchId)) return true;
      return myCommunities.some((c) => c.isGeneral || c.icon === item.communityId);
    },
    [isInFeed, myCommunities],
  );

  const runMutation = useCallback(async (key, fn) => {
    setActionError(null);
    setMutatingIds((prev) => ({ ...prev, [key]: true }));
    try {
      return await fn();
    } catch (err) {
      const mapped = extractCommunityError(err);
      setActionError(mapped);
      throw err;
    } finally {
      setMutatingIds((prev) => {
        const next = { ...prev };
        delete next[key];
        return next;
      });
    }
  }, []);

  const joinCommunity = useCallback(
    (communityId) =>
      runMutation(communityId, () => performJoinCommunity(communityId, { token, userId: user?.id })),
    [runMutation, token, user?.id],
  );

  const leaveCommunity = useCallback(
    (communityId) =>
      runMutation(communityId, () => performLeaveCommunity(communityId, { token, userId: user?.id })),
    [runMutation, token, user?.id],
  );

  const toggleCommunity = useCallback(
    (communityId) => {
      if (snapshot.communities.includes(communityId)) {
        return leaveCommunity(communityId);
      }
      return joinCommunity(communityId);
    },
    [joinCommunity, leaveCommunity, snapshot.communities],
  );

  const joinBranch = useCallback(
    (communityId, branchId) =>
      runMutation(branchId, () => performJoinBranch(branchId, communityId, { token, userId: user?.id })),
    [runMutation, token, user?.id],
  );

  const leaveBranch = useCallback(
    (communityId, branchId) =>
      runMutation(branchId, () => performLeaveBranch(branchId, communityId, { token, userId: user?.id })),
    [runMutation, token, user?.id],
  );

  const toggleBranch = useCallback(
    (communityId, branchId) => {
      if ((snapshot.branches[communityId] ?? []).includes(branchId)) {
        return leaveBranch(communityId, branchId);
      }
      return joinBranch(communityId, branchId);
    },
    [joinBranch, leaveBranch, snapshot.branches],
  );

  const setCommunityBranches = useCallback(
    (communityId, branchIds) =>
      runMutation(communityId, () =>
        performSetCommunityBranches(communityId, branchIds, { token, userId: user?.id }),
      ),
    [runMutation, token, user?.id],
  );

  const completeOnboarding = useCallback(
    (communityIds, branchesByCommunity) =>
      runMutation("onboarding", () =>
        performCompleteOnboarding(communityIds, branchesByCommunity, { token, userId: user?.id }),
      ),
    [runMutation, token, user?.id],
  );

  return {
    isOnboarded: snapshot.onboarded,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    actionError,
    clearActionError: () => setActionError(null),
    mutatingIds,
    isMutating: (id) => Boolean(mutatingIds[id]),
    joinedCommunities: snapshot.communities,
    joinedBranches: snapshot.branches,
    communityMemberships: snapshot.communityMemberships,
    branchMemberships: snapshot.branchMemberships,
    myCommunities,
    isJoined,
    isBranchJoined,
    joinedBranchesOf,
    isInFeed,
    isInMyCommunities,
    completeOnboarding,
    joinCommunity,
    leaveCommunity,
    toggleCommunity,
    joinBranch,
    leaveBranch,
    toggleBranch,
    setCommunityBranches,
    reload,
  };
}

/**
 * جلب قائمة أعضاء مجتمع أو فرع مع Pagination من الخادم.
 */
export function useCommunityMembers({ communityId, branchId, pageSize = 20, enabled = true } = {}) {
  const { token } = useAuth();
  const [members, setMembers] = useState([]);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [hasNextPage, setHasNextPage] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState(null);

  const targetId = branchId || communityId;
  const isBranch = Boolean(branchId);

  const fetchPage = useCallback(
    async (targetPage = 1, { append = false, signal } = {}) => {
      if (!enabled || !targetId || !isGuid(targetId)) {
        setMembers([]);
        setTotalCount(0);
        setTotalPages(0);
        setHasNextPage(false);
        setIsLoading(false);
        setError(null);
        return null;
      }

      setIsLoading(true);
      setError(null);

      try {
        const res = isBranch
          ? await getBranchMembersRequest(targetId, { page: targetPage, pageSize, token, signal })
          : await getCommunityMembersRequest(targetId, { page: targetPage, pageSize, token, signal });

        if (signal?.aborted) return null;

        const nextItems = (Array.isArray(res?.items) ? res.items : []).map(mapMemberDto).filter(Boolean);
        setMembers((current) => {
          if (!append) return nextItems;
          const seen = new Set(current.map((m) => m.userId));
          return [...current, ...nextItems.filter((m) => !seen.has(m.userId))];
        });
        setPage(Number(res?.page ?? targetPage));
        setTotalCount(Number(res?.totalCount ?? nextItems.length));
        setTotalPages(Number(res?.totalPages ?? 1));
        setHasNextPage(Boolean(res?.hasNextPage));
        setIsLoading(false);
        return res;
      } catch (err) {
        if (signal?.aborted) return null;
        setError(extractCommunityError(err));
        setIsLoading(false);
        return null;
      }
    },
    [enabled, isBranch, pageSize, targetId, token],
  );

  useEffect(() => {
    return runAbortableEffect((signal) => fetchPage(1, { append: false, signal }));
  }, [fetchPage]);

  const loadMore = useCallback(() => {
    if (isLoading || !hasNextPage) return Promise.resolve(null);
    return fetchPage(page + 1, { append: true });
  }, [fetchPage, hasNextPage, isLoading, page]);

  const reload = useCallback(() => fetchPage(1, { append: false }), [fetchPage]);

  return {
    members,
    page,
    pageSize,
    totalCount,
    totalPages,
    hasNextPage,
    isLoading,
    error,
    loadMore,
    reload,
  };
}
