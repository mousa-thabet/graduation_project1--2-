import { apiRequest } from "./client.js";

function toQueryString(params) {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      search.set(key, String(value));
    }
  }
  const str = search.toString();
  return str ? `?${str}` : "";
}

export function getPostsRequest(
  { page = 1, pageSize = 20, section, type, communityId, branchId, authorId, tag, search } = {},
  { token, signal, baseUrl } = {},
) {
  const qs = toQueryString({ page, pageSize, section, type, communityId, branchId, authorId, tag, search });
  return apiRequest(`/api/posts${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getFeedRequest(
  { page = 1, pageSize = 20, section, type, includeOwn = true } = {},
  { token, signal, baseUrl } = {},
) {
  const qs = toQueryString({ page, pageSize, section, type, includeOwn });
  return apiRequest(`/api/feed${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getCommunityPostsRequest(
  communityId,
  { page = 1, pageSize = 20, branchId, type, search } = {},
  { token, signal, baseUrl } = {},
) {
  const qs = toQueryString({ page, pageSize, branchId, type, search });
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}/posts${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getBranchPostsRequest(
  communityId,
  branchId,
  { page = 1, pageSize = 20, type, search } = {},
  { token, signal, baseUrl } = {},
) {
  const qs = toQueryString({ page, pageSize, type, search });
  return apiRequest(
    `/api/communities/${encodeURIComponent(communityId)}/branches/${encodeURIComponent(branchId)}/posts${qs}`,
    {
      method: "GET",
      token,
      skipUnauthorizedHandler: !token,
      signal,
      baseUrl,
    },
  );
}

export function getPostByIdRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function createPostRequest(
  {
    section,
    type = "Post",
    communityId = null,
    branchId = null,
    text,
    tags = null,
    mediaIds = null,
    achievementMinutes = null,
    achievementTask = null,
    achievementStreak = null,
  },
  { token, signal, baseUrl } = {},
) {
  return apiRequest("/api/posts", {
    method: "POST",
    body: {
      section,
      type,
      communityId,
      branchId,
      text,
      tags,
      mediaIds,
      achievementMinutes,
      achievementTask,
      achievementStreak,
    },
    token,
    signal,
    baseUrl,
  });
}

export function updatePostRequest(
  postId,
  {
    text,
    tags = null,
    achievementMinutes = null,
    achievementTask = null,
    achievementStreak = null,
  },
  { token, signal, baseUrl } = {},
) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}`, {
    method: "PUT",
    body: {
      text,
      tags,
      achievementMinutes,
      achievementTask,
      achievementStreak,
    },
    token,
    signal,
    baseUrl,
  });
}

export function deletePostRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}`, {
    method: "DELETE",
    token,
    signal,
    baseUrl,
  });
}

export function getPostCommentsRequest(
  postId,
  { page = 1, pageSize = 50, parentCommentId } = {},
  { token, signal, baseUrl } = {},
) {
  const qs = toQueryString({ page, pageSize, parentCommentId });
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/comments${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function addCommentRequest(
  postId,
  { text, parentCommentId = null, replyToHandle = null },
  { token, signal, baseUrl } = {},
) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/comments`, {
    method: "POST",
    body: {
      text,
      parentCommentId,
      replyToHandle,
    },
    token,
    signal,
    baseUrl,
  });
}

export function updateCommentRequest(commentId, { text }, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/comments/${encodeURIComponent(commentId)}`, {
    method: "PUT",
    body: { text },
    token,
    signal,
    baseUrl,
  });
}

export function deleteCommentRequest(commentId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/comments/${encodeURIComponent(commentId)}`, {
    method: "DELETE",
    token,
    signal,
    baseUrl,
  });
}

export function toggleCommentLikeRequest(commentId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/comments/${encodeURIComponent(commentId)}/like`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function togglePostLikeRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/like`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function getPostLikesRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/likes`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function togglePostSaveRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/save`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function getSavedPostsRequest({ page = 1, pageSize = 20 } = {}, { token, signal, baseUrl } = {}) {
  const qs = toQueryString({ page, pageSize });
  return apiRequest(`/api/posts/saved${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getPostPollRequest(postId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/posts/${encodeURIComponent(postId)}/poll`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function votePollRequest(pollId, { optionId }, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/polls/${encodeURIComponent(pollId)}/vote`, {
    method: "POST",
    body: { optionId },
    token,
    signal,
    baseUrl,
  });
}

export function retractPollVoteRequest(pollId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/polls/${encodeURIComponent(pollId)}/vote`, {
    method: "DELETE",
    token,
    signal,
    baseUrl,
  });
}
