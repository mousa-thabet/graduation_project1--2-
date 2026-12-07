import { useEffect, useState } from "react";
import { ApiError } from "../api/client.js";
import { MEDIA_PURPOSE, isGuid, resolveMediaContentUrl, uploadMediaRequest } from "../api/media.js";
import { extractProfileError } from "../api/profileErrors.js";
import { getMyCommunityProfileRequest, updateMyCommunityProfileRequest } from "../api/users.js";
import { useAuth } from "./useAuth.js";

function toTimestamp(isoString) {
  if (!isoString) return Date.now();
  const parsed = Date.parse(isoString);
  return Number.isFinite(parsed) ? parsed : Date.now();
}

function emptyCommunityProfile() {
  return {
    headline: "",
    bio: "",
    university: "",
    website: "",
    joinedAtUtc: null,
    coverMediaId: null,
    coverUrl: null,
    pinnedPostId: null,
  };
}

function isFileLike(value) {
  return value && typeof value === "object" && (value instanceof Blob || typeof value.size === "number");
}

const listeners = new Set();
let inFlightLoad = null;

function createInitialStoreState() {
  return {
    token: null,
    communityProfile: null,
    localPinnedPostId: null,
    isLoading: false,
    isSaving: false,
    hasLoaded: false,
    error: null,
  };
}

let storeState = createInitialStoreState();

function notifyListeners() {
  for (const listener of listeners) {
    listener(storeState);
  }
}

export function resetCommunityProfileStore() {
  inFlightLoad = null;
  storeState = createInitialStoreState();
  notifyListeners();
}

export async function loadCommunityProfileStore(token, { force = false, baseUrl } = {}) {
  if (!token) {
    resetCommunityProfileStore();
    return null;
  }

  if (!force && storeState.token === token && storeState.hasLoaded && !storeState.error) {
    return storeState;
  }

  if (!force && inFlightLoad && storeState.token === token) {
    return inFlightLoad;
  }

  storeState = {
    ...storeState,
    token,
    ...(storeState.token !== token
      ? { communityProfile: null, localPinnedPostId: null, hasLoaded: false }
      : {}),
    isLoading: true,
    error: null,
  };
  notifyListeners();

  const requestPromise = (async () => {
    try {
      const communityProfile = await getMyCommunityProfileRequest(token, { baseUrl }).catch((err) => {
        if (err instanceof ApiError && err.status === 404) return emptyCommunityProfile();
        throw err;
      });

      if (storeState.token !== token) return null;

      storeState = {
        ...storeState,
        communityProfile,
        isLoading: false,
        hasLoaded: true,
        error: null,
      };
      notifyListeners();
      return storeState;
    } catch (err) {
      if (storeState.token !== token) return null;

      storeState = {
        ...storeState,
        isLoading: false,
        error: extractProfileError(err),
      };
      notifyListeners();
      throw err;
    } finally {
      if (inFlightLoad === requestPromise) {
        inFlightLoad = null;
      }
    }
  })();

  inFlightLoad = requestPromise;
  return requestPromise;
}

export async function updateCommunityProfileStore(token, { fields = {}, cover: newCover } = {}, { baseUrl } = {}) {
  if (!token) {
    throw new ApiError({ status: 401, code: "unauthorized", message: "Authentication required." });
  }

  storeState = { ...storeState, isSaving: true };
  notifyListeners();

  try {
    const current = storeState.communityProfile ?? emptyCommunityProfile();

    let nextCoverMediaId = current.coverMediaId ?? null;
    if (isFileLike(newCover)) {
      const uploadedCover = await uploadMediaRequest(
        { file: newCover, purpose: MEDIA_PURPOSE.PROFILE_COVER },
        { token, baseUrl },
      );
      nextCoverMediaId = uploadedCover.id;
    } else if (newCover === null) {
      nextCoverMediaId = null;
    }

    const rawPinnedPostId = "pinnedPostId" in fields ? fields.pinnedPostId : current.pinnedPostId;
    const nextPinnedPostId = isGuid(rawPinnedPostId) ? rawPinnedPostId : null;

    const updated = await updateMyCommunityProfileRequest(
      {
        headline: fields.headline !== undefined ? fields.headline : current.headline ?? "",
        bio: fields.bio !== undefined ? fields.bio : current.bio ?? "",
        university: fields.university !== undefined ? fields.university : current.university ?? "",
        website: fields.website !== undefined ? fields.website : current.website ?? "",
        coverMediaId: nextCoverMediaId,
        pinnedPostId: nextPinnedPostId,
      },
      token,
      { baseUrl },
    );

    storeState = {
      ...storeState,
      communityProfile: updated,
      hasLoaded: true,
      error: null,
      isSaving: false,
    };
    notifyListeners();
    return storeState;
  } catch (err) {
    storeState = { ...storeState, isSaving: false };
    notifyListeners();
    throw err;
  }
}

/**
 * حسابي في التواصل: التخصص والنبذة والجامعة والموقع والغلاف والمنشور المثبّت (من /api/users/me/community-profile).
 * منفصل عن الملف الدراسي في useProfile.
 */
export function useCommunityProfile() {
  const { token } = useAuth();
  const [state, setState] = useState(storeState);

  useEffect(() => {
    listeners.add(setState);
    setState(storeState);
    return () => {
      listeners.delete(setState);
    };
  }, []);

  useEffect(() => {
    if (!token) {
      resetCommunityProfileStore();
      return;
    }

    loadCommunityProfileStore(token).catch(() => {});
  }, [token]);

  async function updateProfile(changes) {
    return updateCommunityProfileStore(token, changes);
  }

  function reload() {
    if (!token) return Promise.resolve(null);
    return loadCommunityProfileStore(token, { force: true });
  }

  function togglePin(postId) {
    const current = state.communityProfile;
    const currentPinned = current?.pinnedPostId ?? state.localPinnedPostId;
    const nextPinned = currentPinned === postId ? null : postId;

    if (!nextPinned || isGuid(nextPinned)) {
      if (token && (state.hasLoaded || current)) {
        updateCommunityProfileStore(token, { fields: { pinnedPostId: nextPinned } }).catch(() => {});
        return;
      }
    }

    storeState = { ...storeState, localPinnedPostId: nextPinned };
    notifyListeners();
  }

  const community = state.token === token ? state.communityProfile : null;
  const coverUrl = resolveMediaContentUrl(community?.coverUrl);

  const profile = {
    headline: community?.headline ?? "",
    bio: community?.bio ?? "",
    university: community?.university ?? "",
    website: community?.website ?? "",
    joinedAt: toTimestamp(community?.joinedAtUtc),
    coverMediaId: community?.coverMediaId ?? null,
    hasCover: Boolean(community?.coverMediaId),
    pinnedPostId: community?.pinnedPostId ?? state.localPinnedPostId ?? null,
  };

  return {
    profile,
    cover: coverUrl,
    communityProfile: community,
    isLoading: Boolean(token) && (state.isLoading || (state.token !== token && !state.error)),
    isSaving: state.isSaving,
    hasLoaded: state.token === token && state.hasLoaded,
    error: state.token === token ? state.error : null,
    reload,
    updateProfile,
    togglePin,
  };
}
