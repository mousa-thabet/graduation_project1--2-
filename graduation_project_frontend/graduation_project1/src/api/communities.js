import { apiRequest } from "./client.js";

const KNOWN_ICON_SLUGS = [
  "general",
  "algorithms",
  "backend",
  "frontend",
  "uiux",
  "databases",
  "ai",
];

function buildQuery(params = {}) {
  const sp = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && String(value).trim() !== "") {
      sp.set(key, String(value));
    }
  }
  const qs = sp.toString();
  return qs ? `?${qs}` : "";
}

export function resolveCommunityIconKey(dto = {}) {
  if (dto.isGeneral) return "general";
  const rawId = String(dto.id ?? "").trim().toLowerCase();
  if (KNOWN_ICON_SLUGS.includes(rawId)) return rawId;

  const haystack = `${dto.nameEn ?? ""} ${dto.nameAr ?? ""} ${dto.name?.en ?? ""} ${dto.name?.ar ?? ""}`
    .toLowerCase();

  if (haystack.includes("backend") || haystack.includes("خلفي") || haystack.includes("الباك")) return "backend";
  if (haystack.includes("frontend") || haystack.includes("أمامي") || haystack.includes("الفرونت")) return "frontend";
  if (haystack.includes("algorithm") || haystack.includes("خوارزم") || haystack.includes("هياكل")) return "algorithms";
  if (haystack.includes("ui") || haystack.includes("ux") || haystack.includes("تصميم") || haystack.includes("واجهات")) return "uiux";
  if (haystack.includes("data") || haystack.includes("database") || haystack.includes("بيانات") || haystack.includes("قواعد")) return "databases";
  if (haystack.includes("ai") || haystack.includes("artificial") || haystack.includes("ذكاء")) return "ai";

  return "general";
}

export function mapBranchDto(dto) {
  if (!dto) return null;
  const memberCount = Number(dto.memberCount ?? dto.members ?? 0);
  const nameAr = dto.nameAr ?? dto.name?.ar ?? "";
  const nameEn = dto.nameEn ?? dto.name?.en ?? nameAr;
  const descriptionAr = dto.descriptionAr ?? dto.description?.ar ?? "";
  const descriptionEn = dto.descriptionEn ?? dto.description?.en ?? descriptionAr;

  return {
    ...dto,
    id: dto.id,
    communityId: dto.communityId,
    nameAr,
    nameEn,
    descriptionAr,
    descriptionEn,
    name: { ar: nameAr, en: nameEn },
    description: { ar: descriptionAr, en: descriptionEn },
    tags: Array.isArray(dto.tags) ? dto.tags : [],
    isSystemDefined: Boolean(dto.isSystemDefined),
    memberCount,
    members: memberCount,
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
  };
}

export function mapCommunityDto(dto, existingBranches = []) {
  if (!dto) return null;
  const rawBranches = Array.isArray(dto.branches) ? dto.branches : existingBranches;
  const branches = rawBranches.map(mapBranchDto).filter(Boolean);
  const memberCount = Number(dto.memberCount ?? dto.members ?? 0);
  const branchCount = Number(dto.branchCount ?? branches.length);
  const nameAr = dto.nameAr ?? dto.name?.ar ?? "";
  const nameEn = dto.nameEn ?? dto.name?.en ?? nameAr;
  const descriptionAr = dto.descriptionAr ?? dto.description?.ar ?? "";
  const descriptionEn = dto.descriptionEn ?? dto.description?.en ?? descriptionAr;

  return {
    ...dto,
    id: dto.id,
    icon: resolveCommunityIconKey(dto),
    nameAr,
    nameEn,
    descriptionAr,
    descriptionEn,
    name: { ar: nameAr, en: nameEn },
    description: { ar: descriptionAr, en: descriptionEn },
    color: dto.color || "#3b82f6",
    isGeneral: Boolean(dto.isGeneral),
    branchCount,
    memberCount,
    members: memberCount,
    branches,
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
  };
}

export function mapMembershipCommunityDto(dto) {
  if (!dto) return null;
  const nameAr = dto.nameAr ?? dto.communityNameAr ?? "";
  const nameEn = dto.nameEn ?? dto.communityNameEn ?? nameAr;
  const descriptionAr = dto.descriptionAr ?? "";
  const descriptionEn = dto.descriptionEn ?? descriptionAr;
  return {
    id: dto.communityId,
    membershipId: dto.membershipId,
    icon: resolveCommunityIconKey({
      id: dto.communityId,
      isGeneral: dto.isGeneral,
      nameAr,
      nameEn,
    }),
    nameAr,
    nameEn,
    descriptionAr,
    descriptionEn,
    name: { ar: nameAr, en: nameEn },
    description: { ar: descriptionAr, en: descriptionEn },
    color: dto.color || "#3b82f6",
    isGeneral: Boolean(dto.isGeneral),
    branchCount: Number(dto.joinedBranchCount ?? 0),
    joinedBranchCount: Number(dto.joinedBranchCount ?? 0),
    memberCount: 0,
    members: 0,
    branches: [],
    joinedAtUtc: dto.joinedAtUtc ?? null,
  };
}

export function mapMemberDto(dto) {
  if (!dto) return null;
  return {
    membershipId: dto.membershipId ?? null,
    userId: dto.userId,
    userName: dto.userName ?? "",
    displayName: dto.displayName || dto.userName || "",
    avatarMediaId: dto.avatarMediaId ?? null,
    joinedAtUtc: dto.joinedAtUtc ?? null,
  };
}

export function getCommunitiesRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/communities", {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getCommunityByIdRequest(communityId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}`, {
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

export function getCommunityBranchByIdRequest(communityId, branchId, { token, signal, baseUrl } = {}) {
  return apiRequest(
    `/api/communities/${encodeURIComponent(communityId)}/branches/${encodeURIComponent(branchId)}`,
    {
      method: "GET",
      token,
      skipUnauthorizedHandler: !token,
      signal,
      baseUrl,
    },
  );
}

export function getBranchByIdRequest(branchId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/branches/${encodeURIComponent(branchId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getMyCommunityMembershipsRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/communities/my-memberships", {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getMyBranchMembershipsRequest(communityId, { token, signal, baseUrl } = {}) {
  const qs = buildQuery(communityId ? { communityId } : {});
  return apiRequest(`/api/branches/my-memberships${qs}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function joinCommunityRequest(communityId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}/join`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function leaveCommunityRequest(communityId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}/leave`, {
    method: "DELETE",
    token,
    signal,
    baseUrl,
  });
}

export function joinBranchRequest(branchId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/branches/${encodeURIComponent(branchId)}/join`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function leaveBranchRequest(branchId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/branches/${encodeURIComponent(branchId)}/leave`, {
    method: "DELETE",
    token,
    signal,
    baseUrl,
  });
}

export function getCommunityMembersRequest(communityId, { page = 1, pageSize = 20, token, signal, baseUrl } = {}) {
  const qs = buildQuery({ page, pageSize });
  return apiRequest(`/api/communities/${encodeURIComponent(communityId)}/members${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getBranchMembersRequest(branchId, { page = 1, pageSize = 20, token, signal, baseUrl } = {}) {
  const qs = buildQuery({ page, pageSize });
  return apiRequest(`/api/branches/${encodeURIComponent(branchId)}/members${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function searchCommunitiesRequest(q, { page = 1, pageSize = 20, token, signal, baseUrl } = {}) {
  const qs = buildQuery({ q: String(q ?? "").trim(), page, pageSize });
  return apiRequest(`/api/search/communities${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}
