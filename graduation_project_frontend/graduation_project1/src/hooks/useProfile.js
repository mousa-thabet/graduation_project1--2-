import { useEffect, useState } from "react";
import { ApiError } from "../api/client.js";
import { MEDIA_PURPOSE, isGuid, resolveMediaContentUrl, uploadMediaRequest } from "../api/media.js";
import { extractProfileError } from "../api/profileErrors.js";
import {
  getMyProfileRequest,
  getMyStudyProfileRequest,
  updateMyProfileRequest,
  updateMyStudyProfileRequest,
} from "../api/users.js";
import { useAuth } from "./useAuth.js";

function toTimestamp(isoString) {
  if (!isoString) return Date.now();
  const parsed = Date.parse(isoString);
  return Number.isFinite(parsed) ? parsed : Date.now();
}

function emptyStudyProfile(createdAtUtc) {
  return {
    bio: "",
    university: "",
    location: "",
    website: "",
    joinedAtUtc: createdAtUtc ?? null,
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
    myProfile: null,
    studyProfile: null,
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

export function resetProfileStore() {
  inFlightLoad = null;
  storeState = createInitialStoreState();
  notifyListeners();
}

export async function loadProfileStore(token, { force = false, baseUrl } = {}) {
  if (!token) {
    resetProfileStore();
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
      ? { myProfile: null, studyProfile: null, localPinnedPostId: null, hasLoaded: false }
      : {}),
    isLoading: true,
    error: null,
  };
  notifyListeners();

  const requestPromise = (async () => {
    try {
      const [myProfile, studyProfile] = await Promise.all([
        getMyProfileRequest(token, { baseUrl }),
        getMyStudyProfileRequest(token, { baseUrl }).catch((err) => {
          if (err instanceof ApiError && err.status === 404) return null;
          throw err;
        }),
      ]);

      if (storeState.token !== token) return null;

      storeState = {
        ...storeState,
        myProfile,
        studyProfile: studyProfile ?? myProfile.studyProfile ?? emptyStudyProfile(myProfile.createdAtUtc),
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

export async function updateProfileStore(token, { fields = {}, avatar, cover } = {}, { baseUrl } = {}) {
  if (!token) {
    throw new ApiError({ status: 401, code: "unauthorized", message: "Authentication required." });
  }

  storeState = { ...storeState, isSaving: true };
  notifyListeners();

  try {
    let nextMyProfile = storeState.myProfile;
    let nextStudyProfile = storeState.studyProfile ?? storeState.myProfile?.studyProfile ?? null;

    const shouldUpdateIdentity = "name" in fields || avatar !== undefined;
    if (shouldUpdateIdentity) {
      let nextAvatarMediaId = nextMyProfile?.avatarMediaId ?? null;
      if (isFileLike(avatar)) {
        const uploadedAvatar = await uploadMediaRequest(
          { file: avatar, purpose: MEDIA_PURPOSE.AVATAR },
          { token, baseUrl },
        );
        nextAvatarMediaId = uploadedAvatar.id;
      } else if (avatar === null) {
        nextAvatarMediaId = null;
      }

      const displayName = String(
        fields.name !== undefined ? fields.name : nextMyProfile?.displayName ?? nextMyProfile?.userName ?? "",
      ).trim();

      nextMyProfile = await updateMyProfileRequest(
        { displayName, avatarMediaId: nextAvatarMediaId },
        token,
        { baseUrl },
      );

      if (!nextStudyProfile && nextMyProfile?.studyProfile) {
        nextStudyProfile = nextMyProfile.studyProfile;
      }
    }

    const shouldUpdateStudy =
      "bio" in fields ||
      "university" in fields ||
      "location" in fields ||
      "website" in fields ||
      cover !== undefined ||
      "pinnedPostId" in fields;

    if (shouldUpdateStudy) {
      let nextCoverMediaId = nextStudyProfile?.coverMediaId ?? null;
      if (isFileLike(cover)) {
        const uploadedCover = await uploadMediaRequest(
          { file: cover, purpose: MEDIA_PURPOSE.PROFILE_COVER },
          { token, baseUrl },
        );
        nextCoverMediaId = uploadedCover.id;
      } else if (cover === null) {
        nextCoverMediaId = null;
      }

      const rawPinnedPostId = "pinnedPostId" in fields ? fields.pinnedPostId : nextStudyProfile?.pinnedPostId;
      const nextPinnedPostId = isGuid(rawPinnedPostId) ? rawPinnedPostId : null;

      nextStudyProfile = await updateMyStudyProfileRequest(
        {
          bio: fields.bio !== undefined ? fields.bio : nextStudyProfile?.bio ?? "",
          university: fields.university !== undefined ? fields.university : nextStudyProfile?.university ?? "",
          location: fields.location !== undefined ? fields.location : nextStudyProfile?.location ?? "",
          website: fields.website !== undefined ? fields.website : nextStudyProfile?.website ?? "",
          coverMediaId: nextCoverMediaId,
          pinnedPostId: nextPinnedPostId,
        },
        token,
        { baseUrl },
      );
    }

    storeState = {
      ...storeState,
      myProfile: nextMyProfile,
      studyProfile: nextStudyProfile ?? storeState.studyProfile,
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
 * حسابي: الاسم والصورة الشخصية (من /api/users/me/profile) والملف الدراسي (من /api/users/me/study-profile).
 */
export function useProfile() {
  const { token, user } = useAuth();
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
      resetProfileStore();
      return;
    }

    loadProfileStore(token).catch(() => {});
  }, [token]);

  async function updateProfile(changes) {
    return updateProfileStore(token, changes);
  }

  function reload() {
    if (!token) return Promise.resolve(null);
    return loadProfileStore(token, { force: true });
  }

  function togglePin(postId) {
    const currentStudy = state.studyProfile ?? state.myProfile?.studyProfile ?? null;
    const currentPinned = currentStudy?.pinnedPostId ?? state.localPinnedPostId;
    const nextPinned = currentPinned === postId ? null : postId;

    if (!nextPinned || isGuid(nextPinned)) {
      if (token && (state.hasLoaded || currentStudy)) {
        updateProfileStore(token, { fields: { pinnedPostId: nextPinned } }).catch(() => {});
        return;
      }
    }

    storeState = { ...storeState, localPinnedPostId: nextPinned };
    notifyListeners();
  }

  const myProfile = state.token === token ? state.myProfile : null;
  const study = state.token === token ? state.studyProfile ?? myProfile?.studyProfile ?? null : null;

  const userName = myProfile?.userName ?? user?.username ?? "";
  const displayName = myProfile?.displayName || userName;
  const avatarUrl = resolveMediaContentUrl(myProfile?.avatarUrl);
  const coverUrl = resolveMediaContentUrl(study?.coverUrl);

  const profile = {
    name: displayName,
    bio: study?.bio ?? "",
    university: study?.university ?? "",
    location: study?.location ?? "",
    website: study?.website ?? "",
    joinedAt: toTimestamp(study?.joinedAtUtc ?? myProfile?.createdAtUtc),
    avatarMediaId: myProfile?.avatarMediaId ?? null,
    hasAvatar: Boolean(myProfile?.avatarMediaId),
    coverMediaId: study?.coverMediaId ?? null,
    hasCover: Boolean(study?.coverMediaId),
    pinnedPostId: study?.pinnedPostId ?? state.localPinnedPostId ?? null,
  };

  const me = {
    id: myProfile?.userId ?? user?.id ?? "",
    handle: userName,
    name: displayName,
    avatar: avatarUrl,
  };

  return {
    profile,
    me,
    cover: coverUrl,
    myProfile,
    studyProfile: study,
    isLoading: Boolean(token) && (state.isLoading || (state.token !== token && !state.error)),
    isSaving: state.isSaving,
    hasLoaded: state.token === token && state.hasLoaded,
    error: state.token === token ? state.error : null,
    reload,
    updateProfile,
    togglePin,
  };
}
