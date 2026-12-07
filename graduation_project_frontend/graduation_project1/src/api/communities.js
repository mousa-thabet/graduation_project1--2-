import { apiRequest } from "./client.js";

export function getCommunitiesRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/communities", {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getCommunityBranchesRequest(communityId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}/branches`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}
