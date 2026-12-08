import { useCallback, useEffect, useState } from "react";
import { useAuth } from "./useAuth.js";
import {
  getBranchByIdRequest,
  getCommunitiesRequest,
  getCommunityBranchesRequest,
  getCommunityByIdRequest,
  mapBranchDto,
  mapCommunityDto,
} from "../api/communities.js";
import { extractCommunityError } from "../api/communityErrors.js";
import { getPostsRequest } from "../api/posts.js";
import { extractPostError } from "../api/postErrors.js";

const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function isGuid(value) {
  return typeof value === "string" && GUID_REGEX.test(value.trim());
}

const INITIAL_STORE = {
  communities: [],
  branchesByCommunity: {},
  isLoading: true,
  hasLoaded: false,
  error: null,
  loadedForToken: null,
};

let store = { ...INITIAL_STORE };
let inFlightList = null;
const inFlightBranches = new Map();
const inFlightDetails = new Map();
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

export function getServerCommunitiesSnapshot() {
  return store;
}

export function resetServerCommunitiesStore() {
  inFlightList = null;
  inFlightBranches.clear();
  inFlightDetails.clear();
  store = { ...INITIAL_STORE };
  notify();
}

export function adjustServerCommunityMemberCount(communityId, communityDelta = 0, branchId = null, branchDelta = 0) {
  if (!communityId) return;
  setStore((current) => {
    const communities = current.communities.map((c) => {
      if (c.id !== communityId) return c;
      const nextCount = Math.max(0, Number(c.memberCount ?? 0) + communityDelta);
      return {
        ...c,
        memberCount: nextCount,
        members: nextCount,
      };
    });

    let branchesByCommunity = current.branchesByCommunity;
    if (branchId && branchDelta !== 0 && Array.isArray(current.branchesByCommunity[communityId])) {
      branchesByCommunity = {
        ...current.branchesByCommunity,
        [communityId]: current.branchesByCommunity[communityId].map((b) => {
          if (b.id !== branchId) return b;
          const nextBranchCount = Math.max(0, Number(b.memberCount ?? 0) + branchDelta);
          return {
            ...b,
            memberCount: nextBranchCount,
            members: nextBranchCount,
          };
        }),
      };
    }

    return { ...current, communities, branchesByCommunity };
  });
}

export async function fetchServerCommunities({ token, force = false, baseUrl } = {}) {
  const tokenKey = token || "__guest__";
  if (!force && store.hasLoaded && store.loadedForToken === tokenKey && !store.error) {
    return store.communities;
  }
  if (inFlightList) return inFlightList;

  setStore((current) => ({
    ...current,
    isLoading: true,
    error: null,
  }));

  inFlightList = getCommunitiesRequest({ token, baseUrl })
    .then((items) => {
      const list = Array.isArray(items) ? items : [];
      setStore((current) => {
        const mapped = list.map((dto) =>
          mapCommunityDto(dto, current.branchesByCommunity[dto.id] ?? []),
        );
        return {
          ...current,
          communities: mapped,
          isLoading: false,
          hasLoaded: true,
          error: null,
          loadedForToken: tokenKey,
        };
      });
      return store.communities;
    })
    .catch((err) => {
      const mappedErr = extractCommunityError(err);
      setStore((current) => ({
        ...current,
        isLoading: false,
        hasLoaded: true,
        error: mappedErr,
        loadedForToken: tokenKey,
      }));
      throw err;
    })
    .finally(() => {
      inFlightList = null;
    });

  return inFlightList;
}

export async function fetchServerCommunityDetail(communityId, { token, force = false, baseUrl } = {}) {
  if (!communityId || !isGuid(communityId)) return null;

  const existing = store.communities.find((c) => c.id === communityId);
  const existingBranches = store.branchesByCommunity[communityId];
  if (!force && existing && Array.isArray(existingBranches)) {
    return { ...existing, branches: existingBranches };
  }

  if (inFlightDetails.has(communityId)) {
    return inFlightDetails.get(communityId);
  }

  const req = getCommunityByIdRequest(communityId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapCommunityDto(dto);
      setStore((current) => {
        const exists = current.communities.some((c) => c.id === communityId);
        const communities = exists
          ? current.communities.map((c) => (c.id === communityId ? mapped : c))
          : [...current.communities, mapped];

        return {
          ...current,
          communities,
          branchesByCommunity: {
            ...current.branchesByCommunity,
            [communityId]: mapped.branches,
          },
        };
      });
      return mapped;
    })
    .finally(() => {
      inFlightDetails.delete(communityId);
    });

  inFlightDetails.set(communityId, req);
  return req;
}

export async function fetchServerCommunityBranches(communityId, { token, force = false, baseUrl } = {}) {
  if (!communityId || !isGuid(communityId)) return [];
  if (!force && Array.isArray(store.branchesByCommunity[communityId])) {
    return store.branchesByCommunity[communityId];
  }
  if (inFlightBranches.has(communityId)) {
    return inFlightBranches.get(communityId);
  }

  const req = getCommunityBranchesRequest(communityId, { token, baseUrl })
    .then((list) => {
      const items = (Array.isArray(list) ? list : []).map(mapBranchDto).filter(Boolean);
      setStore((current) => ({
        ...current,
        branchesByCommunity: {
          ...current.branchesByCommunity,
          [communityId]: items,
        },
        communities: current.communities.map((c) =>
          c.id === communityId ? { ...c, branches: items, branchCount: items.length } : c,
        ),
      }));
      return items;
    })
    .finally(() => {
      inFlightBranches.delete(communityId);
    });

  inFlightBranches.set(communityId, req);
  return req;
}

export async function fetchServerBranchDetail(branchId, { token, baseUrl } = {}) {
  if (!branchId || !isGuid(branchId)) return null;
  const dto = await getBranchByIdRequest(branchId, { token, baseUrl });
  const mapped = mapBranchDto(dto);
  if (!mapped?.communityId) return mapped;

  setStore((current) => {
    const prev = current.branchesByCommunity[mapped.communityId] ?? [];
    const exists = prev.some((b) => b.id === mapped.id);
    const nextBranches = exists
      ? prev.map((b) => (b.id === mapped.id ? mapped : b))
      : [...prev, mapped];
    return {
      ...current,
      branchesByCommunity: {
        ...current.branchesByCommunity,
        [mapped.communityId]: nextBranches,
      },
    };
  });
  return mapped;
}

/**
 * يجلب المجتمعات والفروع الفعلية من Backend عبر متجر مشترك.
 */
export function useServerCommunities() {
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
    const tokenKey = token || "__guest__";
    if (store.hasLoaded && store.loadedForToken === tokenKey && !store.error) return;
    fetchServerCommunities({ token }).catch(() => {});
  }, [isAuthLoading, token]);

  const reload = useCallback(() => {
    return fetchServerCommunities({ token, force: true });
  }, [token]);

  const loadBranches = useCallback(
    (communityId, { force = false } = {}) => {
      return fetchServerCommunityBranches(communityId, { token, force });
    },
    [token],
  );

  const getCommunityDetail = useCallback(
    (communityId, { force = false } = {}) => {
      return fetchServerCommunityDetail(communityId, { token, force });
    },
    [token],
  );

  const getBranchDetail = useCallback(
    (branchId) => {
      return fetchServerBranchDetail(branchId, { token });
    },
    [token],
  );

  const findCommunity = useCallback(
    (communityId) => snapshot.communities.find((c) => c.id === communityId) ?? null,
    [snapshot.communities],
  );

  const findBranch = useCallback(
    (communityId, branchId) => {
      const list = snapshot.branchesByCommunity[communityId] ?? [];
      return list.find((b) => b.id === branchId) ?? null;
    },
    [snapshot.branchesByCommunity],
  );

  return {
    communities: snapshot.communities,
    branchesByCommunity: snapshot.branchesByCommunity,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    reload,
    loadBranches,
    getCommunityDetail,
    getBranchDetail,
    findCommunity,
    findBranch,
  };
}

/**
 * جلب منشورات مستخدم معيّن عبر GET /api/posts?authorId=...&section=...
 */
export function useAuthorPosts(authorId, section) {
  const { token } = useAuth();
  const [items, setItems] = useState([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!authorId || !isGuid(authorId)) {
      setItems([]);
      setIsLoading(false);
      setError(null);
      return undefined;
    }

    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    getPostsRequest({ authorId, section, page: 1, pageSize: 50 }, { token, signal: controller.signal })
      .then((res) => {
        if (controller.signal.aborted) return;
        setItems(Array.isArray(res?.items) ? res.items : []);
        setIsLoading(false);
      })
      .catch((err) => {
        if (controller.signal.aborted) return;
        setItems([]);
        setError(extractPostError(err));
        setIsLoading(false);
      });

    return () => controller.abort();
  }, [authorId, section, token]);

  return { items, isLoading, error };
}
