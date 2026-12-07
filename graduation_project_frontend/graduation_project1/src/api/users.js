import { apiRequest } from "./client.js";

export function getMyProfileRequest(token, options = {}) {
  return apiRequest("/api/users/me/profile", {
    method: "GET",
    token,
    ...options,
  });
}

export function updateMyProfileRequest({ displayName, avatarMediaId = null }, token, options = {}) {
  return apiRequest("/api/users/me/profile", {
    method: "PUT",
    body: {
      displayName,
      avatarMediaId,
    },
    token,
    ...options,
  });
}

export function getMyStudyProfileRequest(token, options = {}) {
  return apiRequest("/api/users/me/study-profile", {
    method: "GET",
    token,
    ...options,
  });
}

export function updateMyStudyProfileRequest(
  { bio = "", university = "", location = "", website = "", coverMediaId = null, pinnedPostId = null },
  token,
  options = {},
) {
  return apiRequest("/api/users/me/study-profile", {
    method: "PUT",
    body: {
      bio,
      university,
      location,
      website,
      coverMediaId,
      pinnedPostId,
    },
    token,
    ...options,
  });
}

export function getMyCommunityProfileRequest(token, options = {}) {
  return apiRequest("/api/users/me/community-profile", {
    method: "GET",
    token,
    ...options,
  });
}

export function updateMyCommunityProfileRequest(
  { headline = "", bio = "", university = "", website = "", coverMediaId = null, pinnedPostId = null },
  token,
  options = {},
) {
  return apiRequest("/api/users/me/community-profile", {
    method: "PUT",
    body: {
      headline,
      bio,
      university,
      website,
      coverMediaId,
      pinnedPostId,
    },
    token,
    ...options,
  });
}

export function getPublicUserProfileRequest(userId, token, options = {}) {
  return apiRequest(`/api/users/${encodeURIComponent(userId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    ...options,
  });
}
