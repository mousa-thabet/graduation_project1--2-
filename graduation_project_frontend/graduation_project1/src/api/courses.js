import { apiRequest } from "./client.js";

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

export function normalizeCourseLevel(level) {
  const value = String(level ?? "Beginner").trim().toLowerCase();
  if (value === "intermediate" || value === "advanced") return value;
  return "beginner";
}

export function normalizeCourseStatus(status) {
  return String(status ?? "Published").trim().toLowerCase();
}

export function mapLessonDto(dto) {
  if (!dto) return null;
  const id = dto.id ?? dto.lessonId;
  const durationMinutes = Number(dto.durationMinutes ?? dto.duration ?? 0);
  const videoMediaId = dto.videoMediaId ?? null;
  const videoName = dto.videoName ?? null;

  return {
    id,
    courseId: dto.courseId ?? null,
    title: dto.title ?? "",
    duration: durationMinutes,
    durationMinutes,
    notes: dto.notes ?? "",
    videoMediaId,
    videoName,
    video: videoMediaId
      ? {
          mediaId: `/api/media/${videoMediaId}`,
          rawMediaId: videoMediaId,
          name: videoName ?? "",
        }
      : null,
    sortOrder: Number(dto.sortOrder ?? 0),
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
  };
}

export function mapCourseDto(dto, { currentUserId } = {}) {
  if (!dto) return null;
  const authorId = dto.authorId ?? null;
  const authorName = dto.authorDisplayName || dto.authorUserName || "";
  const authorHandle = dto.authorUserName || authorId || "";
  const isMine = Boolean(
    currentUserId &&
      authorId &&
      String(authorId).toLowerCase() === String(currentUserId).toLowerCase(),
  );

  const lessons = Array.isArray(dto.lessons)
    ? [...dto.lessons]
        .sort((a, b) => Number(a.sortOrder ?? 0) - Number(b.sortOrder ?? 0))
        .map(mapLessonDto)
        .filter(Boolean)
    : [];

  const lessonCount = Number(dto.lessonCount ?? dto.totalLessonsCount ?? lessons.length);
  const totalDurationMinutes = Number(
    dto.totalDurationMinutes ??
      lessons.reduce((sum, lesson) => sum + Number(lesson.duration ?? 0), 0),
  );
  const enrollmentCount = Number(dto.enrollmentCount ?? dto.students ?? 0);
  const timestamp = dto.publishedAtUtc ?? dto.createdAtUtc ?? dto.enrolledAtUtc;

  return {
    id: dto.id ?? dto.courseId,
    authorId,
    author: {
      id: authorId,
      name: authorName,
      displayName: dto.authorDisplayName ?? "",
      handle: authorHandle,
      userName: dto.authorUserName ?? "",
      badges: [],
    },
    isMine,
    communityId: dto.communityId,
    communityNameAr: dto.communityNameAr ?? "",
    communityNameEn: dto.communityNameEn ?? "",
    branchId: dto.branchId ?? null,
    branchNameAr: dto.branchNameAr ?? null,
    branchNameEn: dto.branchNameEn ?? null,
    level: normalizeCourseLevel(dto.level),
    serverLevel: dto.level ?? "Beginner",
    title: dto.title ?? "",
    description: dto.description ?? "",
    status: normalizeCourseStatus(dto.status),
    lessonCount,
    totalDurationMinutes,
    enrollmentCount,
    students: enrollmentCount,
    createdAt: timestamp ? new Date(timestamp).getTime() : 0,
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
    publishedAtUtc: dto.publishedAtUtc ?? null,
    lessons,
    hasLoadedDetails: Array.isArray(dto.lessons),
  };
}

export function mapMyEnrollmentDto(dto) {
  if (!dto) return null;
  const totalLessonsCount = Number(dto.totalLessonsCount ?? 0);
  const completedLessonsCount = Number(dto.completedLessonsCount ?? 0);
  const completionPercentage = Number(dto.completionPercentage ?? 0);

  return {
    enrollmentId: dto.enrollmentId,
    courseId: dto.courseId,
    title: dto.title ?? "",
    description: dto.description ?? "",
    level: normalizeCourseLevel(dto.level),
    communityId: dto.communityId,
    communityNameAr: dto.communityNameAr ?? "",
    communityNameEn: dto.communityNameEn ?? "",
    branchId: dto.branchId ?? null,
    branchNameAr: dto.branchNameAr ?? null,
    branchNameEn: dto.branchNameEn ?? null,
    enrolledAtUtc: dto.enrolledAtUtc ?? null,
    enrolledAt: dto.enrolledAtUtc ? new Date(dto.enrolledAtUtc).getTime() : null,
    totalLessonsCount,
    completedLessonsCount,
    completionPercentage,
    isCompleted: Boolean(dto.isCompleted),
  };
}

export function mapCourseProgressDto(dto) {
  if (!dto) return null;
  const lessons = Array.isArray(dto.lessons)
    ? [...dto.lessons]
        .sort((a, b) => Number(a.sortOrder ?? 0) - Number(b.sortOrder ?? 0))
        .map((item) => ({
          lessonId: item.lessonId,
          title: item.title ?? "",
          sortOrder: Number(item.sortOrder ?? 0),
          durationMinutes: Number(item.durationMinutes ?? 0),
          isCompleted: Boolean(item.isCompleted),
          completedAtUtc: item.completedAtUtc ?? null,
        }))
    : [];

  return {
    courseEnrollmentId: dto.courseEnrollmentId,
    courseId: dto.courseId,
    courseTitle: dto.courseTitle ?? "",
    enrolledAtUtc: dto.enrolledAtUtc ?? null,
    totalLessonsCount: Number(dto.totalLessonsCount ?? lessons.length),
    completedLessonsCount: Number(dto.completedLessonsCount ?? 0),
    completionPercentage: Number(dto.completionPercentage ?? 0),
    isCompleted: Boolean(dto.isCompleted),
    lessons,
    doneLessonIds: lessons.filter((item) => item.isCompleted).map((item) => item.lessonId),
  };
}

export function getCoursesRequest(
  { communityId, branchId, level, search, token, signal, baseUrl } = {},
) {
  const qs = buildQuery({ communityId, branchId, level, search });
  return apiRequest(`/api/courses${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getMyEnrollmentsRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/courses/my-enrollments", {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getCourseByIdRequest(courseId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/courses/${encodeURIComponent(courseId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getCourseLessonsRequest(courseId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/courses/${encodeURIComponent(courseId)}/lessons`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function enrollInCourseRequest(courseId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/courses/${encodeURIComponent(courseId)}/enroll`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function getCourseProgressRequest(courseId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/courses/${encodeURIComponent(courseId)}/progress`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getLessonByIdRequest(lessonId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/lessons/${encodeURIComponent(lessonId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function recordLessonProgressRequest(lessonId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/lessons/${encodeURIComponent(lessonId)}/progress`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function searchCoursesRequest(
  q,
  { page = 1, pageSize = 20, token, signal, baseUrl } = {},
) {
  const qs = buildQuery({ q: String(q ?? "").trim(), page, pageSize });
  return apiRequest(`/api/search/courses${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}
