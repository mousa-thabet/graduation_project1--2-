import { useCallback, useEffect, useMemo, useState } from "react";
import { useAuth } from "./useAuth.js";
import { isGuid } from "./useServerCommunities.js";
import {
  enrollInCourseRequest,
  getCourseByIdRequest,
  getCourseLessonsRequest,
  getCourseProgressRequest,
  getCoursesRequest,
  getLessonByIdRequest,
  getMyEnrollmentsRequest,
  mapCourseDto,
  mapCourseProgressDto,
  mapLessonDto,
  mapMyEnrollmentDto,
  recordLessonProgressRequest,
} from "../api/courses.js";
import { extractCourseError } from "../api/courseErrors.js";

const INITIAL_STORE = {
  courses: [],
  detailsById: {},
  enrollmentsByCourse: {},
  progressByCourse: {},
  isLoading: true,
  hasLoaded: false,
  error: null,
  isEnrollmentsLoading: false,
  enrollmentsLoaded: false,
  enrollmentsError: null,
  loadedForKey: null,
};

let store = { ...INITIAL_STORE };
let inFlightCourses = null;
let inFlightEnrollments = null;
const inFlightDetails = new Map();
const inFlightProgress = new Map();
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

export function getCoursesSnapshot() {
  return store;
}

export function resetCoursesStore() {
  inFlightCourses = null;
  inFlightEnrollments = null;
  inFlightDetails.clear();
  inFlightProgress.clear();
  store = { ...INITIAL_STORE };
  notify();
}

function mergeCourseWithDetail(baseCourse, detail) {
  if (!detail) return baseCourse;
  return {
    ...baseCourse,
    ...detail,
    lessons: detail.lessons?.length ? detail.lessons : baseCourse.lessons ?? [],
    hasLoadedDetails: Boolean(detail.hasLoadedDetails || baseCourse.hasLoadedDetails),
  };
}

export async function fetchCourses({
  communityId,
  branchId,
  level,
  search,
  token,
  currentUserId,
  force = false,
  baseUrl,
} = {}) {
  const tokenKey = `${currentUserId || "guest"}:${token || "__guest__"}`;
  const hasFilters = Boolean(communityId || branchId || level || search);

  if (!hasFilters && !force && store.hasLoaded && store.loadedForKey === tokenKey && !store.error) {
    return store.courses;
  }
  if (!hasFilters && inFlightCourses) return inFlightCourses;

  setStore((current) => ({
    ...current,
    isLoading: true,
    error: null,
  }));

  const req = getCoursesRequest({ communityId, branchId, level, search, token, baseUrl })
    .then((items) => {
      const list = Array.isArray(items) ? items : [];
      const mapped = list
        .map((dto) => {
          const item = mapCourseDto(dto, { currentUserId });
          return item ? mergeCourseWithDetail(item, store.detailsById[item.id]) : null;
        })
        .filter(Boolean);

      if (!hasFilters) {
        setStore((current) => ({
          ...current,
          courses: mapped,
          isLoading: false,
          hasLoaded: true,
          error: null,
          loadedForKey: tokenKey,
        }));
      } else {
        setStore((current) => ({
          ...current,
          isLoading: false,
          error: null,
        }));
      }

      return mapped;
    })
    .catch((err) => {
      const mappedErr = extractCourseError(err);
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
      if (!hasFilters) inFlightCourses = null;
    });

  if (!hasFilters) inFlightCourses = req;
  return req;
}

export async function fetchMyEnrollments({ token, force = false, baseUrl } = {}) {
  if (!token) {
    setStore((current) => ({
      ...current,
      enrollmentsByCourse: {},
      progressByCourse: {},
      isEnrollmentsLoading: false,
      enrollmentsLoaded: true,
      enrollmentsError: null,
    }));
    return {};
  }

  if (!force && store.enrollmentsLoaded && !store.enrollmentsError && store.loadedForKey?.endsWith(`:${token}`)) {
    return store.enrollmentsByCourse;
  }
  if (inFlightEnrollments) return inFlightEnrollments;

  setStore((current) => ({
    ...current,
    isEnrollmentsLoading: true,
    enrollmentsError: null,
  }));

  inFlightEnrollments = getMyEnrollmentsRequest({ token, baseUrl })
    .then((items) => {
      const list = Array.isArray(items) ? items : [];
      const map = {};
      for (const dto of list) {
        const mapped = mapMyEnrollmentDto(dto);
        if (mapped?.courseId) map[mapped.courseId] = mapped;
      }

      setStore((current) => ({
        ...current,
        enrollmentsByCourse: map,
        isEnrollmentsLoading: false,
        enrollmentsLoaded: true,
        enrollmentsError: null,
      }));

      return map;
    })
    .catch((err) => {
      const mappedErr = extractCourseError(err);
      setStore((current) => ({
        ...current,
        isEnrollmentsLoading: false,
        enrollmentsLoaded: true,
        enrollmentsError: mappedErr,
      }));
      throw err;
    })
    .finally(() => {
      inFlightEnrollments = null;
    });

  return inFlightEnrollments;
}

export async function fetchCourseDetail(courseId, { token, currentUserId, force = false, baseUrl } = {}) {
  if (!courseId || !isGuid(courseId)) return null;
  if (!force && store.detailsById[courseId]?.hasLoadedDetails) {
    return store.detailsById[courseId];
  }
  if (inFlightDetails.has(courseId)) return inFlightDetails.get(courseId);

  const req = getCourseByIdRequest(courseId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapCourseDto(dto, { currentUserId });
      if (!mapped) return null;

      setStore((current) => {
        const exists = current.courses.some((c) => c.id === courseId);
        const courses = exists
          ? current.courses.map((c) => (c.id === courseId ? mergeCourseWithDetail(c, mapped) : c))
          : [mapped, ...current.courses];

        return {
          ...current,
          courses,
          detailsById: {
            ...current.detailsById,
            [courseId]: mapped,
          },
        };
      });

      return mapped;
    })
    .finally(() => {
      inFlightDetails.delete(courseId);
    });

  inFlightDetails.set(courseId, req);
  return req;
}

export async function fetchCourseLessons(courseId, { token, baseUrl } = {}) {
  if (!courseId || !isGuid(courseId)) return [];
  const list = await getCourseLessonsRequest(courseId, { token, baseUrl });
  const lessons = (Array.isArray(list) ? list : [])
    .map(mapLessonDto)
    .filter(Boolean)
    .sort((a, b) => a.sortOrder - b.sortOrder);

  setStore((current) => {
    const existingDetail = current.detailsById[courseId];
    const nextDetailsById = existingDetail
      ? {
          ...current.detailsById,
          [courseId]: { ...existingDetail, lessons, lessonCount: lessons.length },
        }
      : current.detailsById;

    return {
      ...current,
      detailsById: nextDetailsById,
      courses: current.courses.map((c) =>
        c.id === courseId ? { ...c, lessons, lessonCount: lessons.length } : c,
      ),
    };
  });

  return lessons;
}

export async function fetchLessonDetail(lessonId, { token, baseUrl } = {}) {
  if (!lessonId || !isGuid(lessonId)) return null;
  const dto = await getLessonByIdRequest(lessonId, { token, baseUrl });
  const lesson = mapLessonDto(dto);
  if (!lesson?.courseId) return lesson;

  setStore((current) => {
    const courseId = lesson.courseId;
    const patchLessons = (list = []) => {
      const exists = list.some((item) => item.id === lesson.id);
      return exists ? list.map((item) => (item.id === lesson.id ? lesson : item)) : [...list, lesson];
    };

    const existingDetail = current.detailsById[courseId];
    const nextDetailsById = existingDetail
      ? { ...current.detailsById, [courseId]: { ...existingDetail, lessons: patchLessons(existingDetail.lessons) } }
      : current.detailsById;

    return {
      ...current,
      detailsById: nextDetailsById,
      courses: current.courses.map((c) =>
        c.id === courseId ? { ...c, lessons: patchLessons(c.lessons) } : c,
      ),
    };
  });

  return lesson;
}

export async function fetchCourseProgress(courseId, { token, force = false, baseUrl } = {}) {
  if (!token || !courseId || !isGuid(courseId)) return null;
  if (!force && store.progressByCourse[courseId]) return store.progressByCourse[courseId];
  if (inFlightProgress.has(courseId)) return inFlightProgress.get(courseId);

  const req = getCourseProgressRequest(courseId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapCourseProgressDto(dto);
      if (!mapped) return null;

      setStore((current) => ({
        ...current,
        progressByCourse: {
          ...current.progressByCourse,
          [courseId]: mapped,
        },
        enrollmentsByCourse: {
          ...current.enrollmentsByCourse,
          [courseId]: current.enrollmentsByCourse[courseId]
            ? {
                ...current.enrollmentsByCourse[courseId],
                completedLessonsCount: mapped.completedLessonsCount,
                totalLessonsCount: mapped.totalLessonsCount,
                completionPercentage: mapped.completionPercentage,
                isCompleted: mapped.isCompleted,
              }
            : current.enrollmentsByCourse[courseId],
        },
      }));

      return mapped;
    })
    .catch((err) => {
      const mappedErr = extractCourseError(err);
      // عدم وجود تسجيل نشط ليس خطأً فادحًا في عرض التقدم
      if (mappedErr.code === "enrollmentNotFound") {
        setStore((current) => {
          const nextProgress = { ...current.progressByCourse };
          delete nextProgress[courseId];
          return { ...current, progressByCourse: nextProgress };
        });
        return null;
      }
      throw err;
    })
    .finally(() => {
      inFlightProgress.delete(courseId);
    });

  inFlightProgress.set(courseId, req);
  return req;
}

export async function performEnrollInCourse(courseId, { token, currentUserId, baseUrl } = {}) {
  if (!courseId || !isGuid(courseId)) return null;

  let response = null;
  try {
    response = await enrollInCourseRequest(courseId, { token, baseUrl });
  } catch (err) {
    if (extractCourseError(err).code === "alreadyEnrolled") {
      await fetchMyEnrollments({ token, force: true, baseUrl }).catch(() => {});
      await fetchCourseProgress(courseId, { token, force: true, baseUrl }).catch(() => {});
      return { alreadyEnrolled: true };
    }
    throw err;
  }

  const wasEnrolled = Boolean(store.enrollmentsByCourse[courseId]);
  setStore((current) => {
    const existingCourse =
      current.detailsById[courseId] ?? current.courses.find((c) => c.id === courseId);
    const totalLessonsCount = existingCourse?.lessonCount ?? existingCourse?.lessons?.length ?? 0;

    const bumpCount = (c) => {
      if (c.id !== courseId || wasEnrolled) return c;
      const nextCount = Number(c.enrollmentCount ?? c.students ?? 0) + 1;
      return { ...c, enrollmentCount: nextCount, students: nextCount };
    };

    return {
      ...current,
      courses: current.courses.map(bumpCount),
      detailsById: current.detailsById[courseId]
        ? { ...current.detailsById, [courseId]: bumpCount(current.detailsById[courseId]) }
        : current.detailsById,
      enrollmentsByCourse: {
        ...current.enrollmentsByCourse,
        [courseId]: {
          enrollmentId: response.enrollmentId,
          courseId: response.courseId ?? courseId,
          title: response.courseTitle ?? existingCourse?.title ?? "",
          description: existingCourse?.description ?? "",
          level: existingCourse?.level ?? "beginner",
          communityId: existingCourse?.communityId,
          communityNameAr: existingCourse?.communityNameAr ?? "",
          communityNameEn: existingCourse?.communityNameEn ?? "",
          branchId: existingCourse?.branchId ?? null,
          branchNameAr: existingCourse?.branchNameAr ?? null,
          branchNameEn: existingCourse?.branchNameEn ?? null,
          enrolledAtUtc: response.enrolledAtUtc ?? null,
          enrolledAt: response.enrolledAtUtc ? new Date(response.enrolledAtUtc).getTime() : Date.now(),
          totalLessonsCount,
          completedLessonsCount: 0,
          completionPercentage: 0,
          isCompleted: false,
        },
      },
    };
  });

  await Promise.all([
    fetchMyEnrollments({ token, force: true, baseUrl }).catch(() => {}),
    fetchCourseProgress(courseId, { token, force: true, baseUrl }).catch(() => {}),
  ]);

  if (!store.detailsById[courseId]) {
    await fetchCourseDetail(courseId, { token, currentUserId, baseUrl }).catch(() => {});
  }

  return response;
}

export async function performCompleteLesson(courseId, lessonId, { token, baseUrl } = {}) {
  if (!lessonId || !isGuid(lessonId)) return null;
  const response = await recordLessonProgressRequest(lessonId, { token, baseUrl });
  const targetCourseId = response?.courseId || courseId;

  setStore((current) => {
    const existingProgress = current.progressByCourse[targetCourseId] ?? {
      courseEnrollmentId: response.courseEnrollmentId,
      courseId: targetCourseId,
      courseTitle: current.detailsById[targetCourseId]?.title ?? "",
      enrolledAtUtc: current.enrollmentsByCourse[targetCourseId]?.enrolledAtUtc ?? null,
      lessons: [],
      doneLessonIds: [],
    };

    const doneSet = new Set(existingProgress.doneLessonIds ?? []);
    doneSet.add(response.lessonId ?? lessonId);

    const updatedLessons = existingProgress.lessons.map((item) =>
      item.lessonId === (response.lessonId ?? lessonId)
        ? { ...item, isCompleted: true, completedAtUtc: response.completedAtUtc }
        : item,
    );

    const nextProgress = {
      ...existingProgress,
      courseEnrollmentId: response.courseEnrollmentId ?? existingProgress.courseEnrollmentId,
      totalLessonsCount: Number(response.totalLessonsCount ?? existingProgress.totalLessonsCount ?? 0),
      completedLessonsCount: Number(response.completedLessonsCount ?? doneSet.size),
      completionPercentage: Number(response.completionPercentage ?? 0),
      isCompleted: Boolean(response.isCourseCompleted),
      lessons: updatedLessons,
      doneLessonIds: [...doneSet],
    };

    const prevEnrollment = current.enrollmentsByCourse[targetCourseId];
    const nextEnrollments = prevEnrollment
      ? {
          ...current.enrollmentsByCourse,
          [targetCourseId]: {
            ...prevEnrollment,
            totalLessonsCount: nextProgress.totalLessonsCount,
            completedLessonsCount: nextProgress.completedLessonsCount,
            completionPercentage: nextProgress.completionPercentage,
            isCompleted: nextProgress.isCompleted,
          },
        }
      : current.enrollmentsByCourse;

    return {
      ...current,
      progressByCourse: {
        ...current.progressByCourse,
        [targetCourseId]: nextProgress,
      },
      enrollmentsByCourse: nextEnrollments,
    };
  });

  return response;
}

/**
 * دورات التواصل والتعلّم من AreaTk Backend.
 */
export function useCourses() {
  const { token, user, isLoading: isAuthLoading } = useAuth();
  const [snapshot, setSnapshot] = useState(() => store);
  const currentUserId = user?.id ?? null;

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
    fetchCourses({ token, currentUserId }).catch(() => {});
    fetchMyEnrollments({ token }).catch(() => {});
  }, [currentUserId, isAuthLoading, token]);

  const courses = useMemo(() => {
    return snapshot.courses.map((course) => {
      const detail = snapshot.detailsById[course.id];
      return detail ? mergeCourseWithDetail(course, detail) : course;
    });
  }, [snapshot.courses, snapshot.detailsById]);

  const findCourse = useCallback(
    (id) => {
      if (!id) return null;
      const detail = snapshot.detailsById[id];
      const base = snapshot.courses.find((c) => c.id === id) ?? null;
      if (detail && base) return mergeCourseWithDetail(base, detail);
      if (detail) return detail;
      if (base) return base;
      const enrollment = snapshot.enrollmentsByCourse[id];
      if (!enrollment) return null;
      return mapCourseDto(
        {
          id: enrollment.courseId,
          communityId: enrollment.communityId,
          communityNameAr: enrollment.communityNameAr,
          communityNameEn: enrollment.communityNameEn,
          branchId: enrollment.branchId,
          branchNameAr: enrollment.branchNameAr,
          branchNameEn: enrollment.branchNameEn,
          level: enrollment.level,
          title: enrollment.title,
          description: enrollment.description,
          status: "Published",
          lessonCount: enrollment.totalLessonsCount,
          enrolledAtUtc: enrollment.enrolledAtUtc,
        },
        { currentUserId },
      );
    },
    [currentUserId, snapshot.courses, snapshot.detailsById, snapshot.enrollmentsByCourse],
  );

  const enrolledCourses = useMemo(() => {
    const map = new Map(courses.map((course) => [course.id, course]));
    return Object.values(snapshot.enrollmentsByCourse).map((enrollment) => {
      const fromCatalog = map.get(enrollment.courseId);
      if (fromCatalog) return fromCatalog;
      return mapCourseDto(
        {
          id: enrollment.courseId,
          communityId: enrollment.communityId,
          communityNameAr: enrollment.communityNameAr,
          communityNameEn: enrollment.communityNameEn,
          branchId: enrollment.branchId,
          branchNameAr: enrollment.branchNameAr,
          branchNameEn: enrollment.branchNameEn,
          level: enrollment.level,
          title: enrollment.title,
          description: enrollment.description,
          status: "Published",
          lessonCount: enrollment.totalLessonsCount,
          enrolledAtUtc: enrollment.enrolledAtUtc,
        },
        { currentUserId },
      );
    });
  }, [courses, currentUserId, snapshot.enrollmentsByCourse]);

  const isEnrolled = useCallback(
    (courseId) => Boolean(snapshot.enrollmentsByCourse[courseId]),
    [snapshot.enrollmentsByCourse],
  );

  const isLessonDone = useCallback(
    (courseId, lessonId) => {
      const progress = snapshot.progressByCourse[courseId];
      if (!progress) return false;
      return progress.doneLessonIds?.includes(lessonId) ?? false;
    },
    [snapshot.progressByCourse],
  );

  const percentOf = useCallback(
    (course) => {
      const courseId = course?.id ?? course?.courseId;
      if (!courseId) return 0;
      const progress = snapshot.progressByCourse[courseId];
      if (progress && typeof progress.completionPercentage === "number") {
        return Math.round(progress.completionPercentage);
      }
      const enrollment = snapshot.enrollmentsByCourse[courseId];
      if (enrollment && typeof enrollment.completionPercentage === "number") {
        return Math.round(enrollment.completionPercentage);
      }
      return 0;
    },
    [snapshot.enrollmentsByCourse, snapshot.progressByCourse],
  );

  const reload = useCallback(
    (filters = {}) => fetchCourses({ ...filters, token, currentUserId, force: true }),
    [currentUserId, token],
  );

  const reloadEnrollments = useCallback(
    () => fetchMyEnrollments({ token, force: true }),
    [token],
  );

  const loadCourseDetail = useCallback(
    (courseId, { force = false } = {}) =>
      fetchCourseDetail(courseId, { token, currentUserId, force }),
    [currentUserId, token],
  );

  const loadCourseLessons = useCallback(
    (courseId) => fetchCourseLessons(courseId, { token }),
    [token],
  );

  const loadLessonDetail = useCallback(
    (lessonId) => fetchLessonDetail(lessonId, { token }),
    [token],
  );

  const loadCourseProgress = useCallback(
    (courseId, { force = false } = {}) =>
      fetchCourseProgress(courseId, { token, force }),
    [token],
  );

  const enroll = useCallback(
    (courseId) => performEnrollInCourse(courseId, { token, currentUserId }),
    [currentUserId, token],
  );

  const completeLesson = useCallback(
    (courseId, lessonId) => performCompleteLesson(courseId, lessonId, { token }),
    [token],
  );

  const toggleLesson = useCallback(
    (courseId, lessonId) => {
      if (isLessonDone(courseId, lessonId)) {
        return Promise.resolve({ alreadyCompleted: true });
      }
      return completeLesson(courseId, lessonId);
    },
    [completeLesson, isLessonDone],
  );

  return {
    courses,
    enrolledCourses,
    enrollmentsByCourse: snapshot.enrollmentsByCourse,
    progressByCourse: snapshot.progressByCourse,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    isEnrollmentsLoading: snapshot.isEnrollmentsLoading,
    enrollmentsLoaded: snapshot.enrollmentsLoaded,
    enrollmentsError: snapshot.enrollmentsError,
    isAuthoringSupported: false,
    isUnenrollSupported: false,
    findCourse,
    reload,
    reloadEnrollments,
    loadCourseDetail,
    loadCourseLessons,
    loadLessonDetail,
    loadCourseProgress,
    isEnrolled,
    enroll,
    completeLesson,
    toggleLesson,
    isLessonDone,
    percentOf,
  };
}
