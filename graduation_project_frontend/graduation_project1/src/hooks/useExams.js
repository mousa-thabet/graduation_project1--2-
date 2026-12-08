import { useCallback, useEffect, useMemo, useState } from "react";
import { useAuth } from "./useAuth.js";
import { deleteMedia } from "../utils/mediaStore.js";
import { isGuid } from "./useServerCommunities.js";

export const examImages = (exam) => (exam?.questions ?? []).map((question) => question.image).filter(Boolean);

export function deleteImages(ids) {
  (ids ?? []).forEach((id) => deleteMedia(id).catch(() => {}));
}
import {
  getExamAttemptByIdRequest,
  getExamAttemptResultRequest,
  getExamByIdRequest,
  getExamsRequest,
  getMyExamAttemptsRequest,
  mapExamAttemptDetailDto,
  mapExamAttemptResultDto,
  mapExamDto,
  mapMyExamAttemptDto,
  startExamAttemptRequest,
  submitExamAttemptRequest,
} from "../api/exams.js";
import { extractExamError } from "../api/examErrors.js";

const INITIAL_STORE = {
  exams: [],
  detailsById: {},
  myAttempts: [],
  attemptsById: {},
  resultsByAttemptId: {},
  resultsByExamId: {},
  isLoading: true,
  hasLoaded: false,
  error: null,
  isAttemptsLoading: false,
  attemptsLoaded: false,
  attemptsError: null,
  loadedForKey: null,
};

let store = { ...INITIAL_STORE };
let inFlightExams = null;
let inFlightAttempts = null;
const inFlightDetails = new Map();
const inFlightAttemptDetails = new Map();
const inFlightResults = new Map();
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

export function getExamsSnapshot() {
  return store;
}

export function resetExamsStore() {
  inFlightExams = null;
  inFlightAttempts = null;
  inFlightDetails.clear();
  inFlightAttemptDetails.clear();
  inFlightResults.clear();
  store = { ...INITIAL_STORE };
  notify();
}

function mergeExamWithDetail(baseExam, detail) {
  if (!detail) return baseExam;
  return {
    ...baseExam,
    ...detail,
    questions: detail.questions?.length ? detail.questions : baseExam.questions ?? [],
    hasLoadedDetails: Boolean(detail.hasLoadedDetails || baseExam.hasLoadedDetails),
  };
}

function buildResultsByExam(myAttempts, existingResultsByExamId = {}, resultsByAttemptId = {}) {
  const next = { ...existingResultsByExamId };
  const submitted = myAttempts
    .filter((item) => item.isSubmitted && item.score !== null)
    .sort((a, b) => new Date(b.submittedAtUtc || b.startedAtUtc).getTime() - new Date(a.submittedAtUtc || a.startedAtUtc).getTime());

  for (const attempt of submitted) {
    if (!next[attempt.examId]) {
      const fullResult = resultsByAttemptId[attempt.attemptId];
      next[attempt.examId] = fullResult ?? attempt;
    } else if (resultsByAttemptId[next[attempt.examId].attemptId]) {
      next[attempt.examId] = resultsByAttemptId[next[attempt.examId].attemptId];
    }
  }
  return next;
}

export async function fetchExams({
  communityId,
  branchId,
  search,
  token,
  currentUserId,
  force = false,
  baseUrl,
} = {}) {
  const tokenKey = `${currentUserId || "guest"}:${token || "__guest__"}`;
  const hasFilters = Boolean(communityId || branchId || search);

  if (!hasFilters && !force && store.hasLoaded && store.loadedForKey === tokenKey && !store.error) {
    return store.exams;
  }
  if (!hasFilters && inFlightExams) return inFlightExams;

  setStore((current) => ({
    ...current,
    isLoading: true,
    error: null,
  }));

  const req = getExamsRequest({ communityId, branchId, search, token, baseUrl })
    .then((items) => {
      const list = Array.isArray(items) ? items : [];
      const mapped = list
        .map((dto) => {
          const item = mapExamDto(dto, { currentUserId });
          return item ? mergeExamWithDetail(item, store.detailsById[item.id]) : null;
        })
        .filter(Boolean);

      if (!hasFilters) {
        setStore((current) => ({
          ...current,
          exams: mapped,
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
      const mappedErr = extractExamError(err);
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
      if (!hasFilters) inFlightExams = null;
    });

  if (!hasFilters) inFlightExams = req;
  return req;
}

export async function fetchExamDetail(examId, { token, currentUserId, force = false, baseUrl } = {}) {
  if (!examId || !isGuid(examId)) return null;
  if (!force && store.detailsById[examId]?.hasLoadedDetails) {
    return store.detailsById[examId];
  }
  if (inFlightDetails.has(examId)) return inFlightDetails.get(examId);

  const req = getExamByIdRequest(examId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapExamDto(dto, { currentUserId });
      if (!mapped) return null;

      setStore((current) => {
        const exists = current.exams.some((e) => e.id === examId);
        const exams = exists
          ? current.exams.map((e) => (e.id === examId ? mergeExamWithDetail(e, mapped) : e))
          : [mapped, ...current.exams];

        return {
          ...current,
          exams,
          detailsById: {
            ...current.detailsById,
            [examId]: mapped,
          },
        };
      });

      return mapped;
    })
    .finally(() => {
      inFlightDetails.delete(examId);
    });

  inFlightDetails.set(examId, req);
  return req;
}

export async function fetchMyExamAttempts({ token, force = false, baseUrl } = {}) {
  if (!token) {
    setStore((current) => ({
      ...current,
      myAttempts: [],
      attemptsById: {},
      resultsByAttemptId: {},
      resultsByExamId: {},
      isAttemptsLoading: false,
      attemptsLoaded: true,
      attemptsError: null,
    }));
    return [];
  }

  if (!force && store.attemptsLoaded && !store.attemptsError && store.loadedForKey?.endsWith(`:${token}`)) {
    return store.myAttempts;
  }
  if (inFlightAttempts) return inFlightAttempts;

  setStore((current) => ({
    ...current,
    isAttemptsLoading: true,
    attemptsError: null,
  }));

  inFlightAttempts = getMyExamAttemptsRequest({ token, baseUrl })
    .then((items) => {
      const list = (Array.isArray(items) ? items : []).map(mapMyExamAttemptDto).filter(Boolean);
      setStore((current) => ({
        ...current,
        myAttempts: list,
        resultsByExamId: buildResultsByExam(list, {}, current.resultsByAttemptId),
        isAttemptsLoading: false,
        attemptsLoaded: true,
        attemptsError: null,
      }));
      return list;
    })
    .catch((err) => {
      const mappedErr = extractExamError(err);
      setStore((current) => ({
        ...current,
        isAttemptsLoading: false,
        attemptsLoaded: true,
        attemptsError: mappedErr,
      }));
      throw err;
    })
    .finally(() => {
      inFlightAttempts = null;
    });

  return inFlightAttempts;
}

export async function performStartAttempt(examId, { token, baseUrl } = {}) {
  if (!examId || !isGuid(examId)) return null;
  const dto = await startExamAttemptRequest(examId, { token, baseUrl });
  const mapped = mapExamAttemptDetailDto(dto);
  if (!mapped) return null;

  setStore((current) => {
    const parentExam = current.detailsById[examId] ?? current.exams.find((e) => e.id === examId);
    const summaryItem = {
      attemptId: mapped.attemptId,
      examId: mapped.examId,
      examVersionId: mapped.examVersionId,
      versionNumber: mapped.versionNumber,
      title: mapped.title,
      communityId: parentExam?.communityId ?? null,
      branchId: parentExam?.branchId ?? null,
      duration: mapped.durationMinutes,
      durationMinutes: mapped.durationMinutes,
      startedAtUtc: mapped.startedAtUtc,
      expiresAtUtc: mapped.expiresAtUtc,
      submittedAtUtc: null,
      finishedAt: null,
      isSubmitted: false,
      isExpired: false,
      score: null,
      totalQuestions: mapped.totalQuestions,
      total: mapped.totalQuestions,
      percentage: null,
    };

    const bumpAttemptCount = (e) =>
      e.id === examId ? { ...e, attemptCount: Number(e.attemptCount ?? 0) + 1 } : e;

    return {
      ...current,
      exams: current.exams.map(bumpAttemptCount),
      myAttempts: [summaryItem, ...current.myAttempts.filter((a) => a.attemptId !== mapped.attemptId)],
      attemptsById: {
        ...current.attemptsById,
        [mapped.attemptId]: mapped,
      },
    };
  });

  return mapped;
}

export async function fetchExamAttemptDetail(attemptId, { token, force = false, baseUrl } = {}) {
  if (!attemptId || !isGuid(attemptId)) return null;
  if (!force && store.attemptsById[attemptId]) return store.attemptsById[attemptId];
  if (inFlightAttemptDetails.has(attemptId)) return inFlightAttemptDetails.get(attemptId);

  const req = getExamAttemptByIdRequest(attemptId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapExamAttemptDetailDto(dto);
      if (!mapped) return null;

      setStore((current) => ({
        ...current,
        attemptsById: {
          ...current.attemptsById,
          [attemptId]: mapped,
        },
      }));
      return mapped;
    })
    .finally(() => {
      inFlightAttemptDetails.delete(attemptId);
    });

  inFlightAttemptDetails.set(attemptId, req);
  return req;
}

export async function fetchExamAttemptResult(attemptId, { token, force = false, baseUrl } = {}) {
  if (!attemptId || !isGuid(attemptId)) return null;
  if (!force && store.resultsByAttemptId[attemptId]) return store.resultsByAttemptId[attemptId];
  if (inFlightResults.has(attemptId)) return inFlightResults.get(attemptId);

  const req = getExamAttemptResultRequest(attemptId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapExamAttemptResultDto(dto);
      if (!mapped) return null;

      setStore((current) => {
        const nextResultsByAttemptId = {
          ...current.resultsByAttemptId,
          [attemptId]: mapped,
        };
        const updatedAttempts = current.myAttempts.map((item) =>
          item.attemptId === attemptId
            ? {
                ...item,
                submittedAtUtc: mapped.submittedAtUtc,
                finishedAt: mapped.finishedAt,
                isSubmitted: true,
                isExpired: false,
                score: mapped.score,
                totalQuestions: mapped.totalQuestions,
                total: mapped.totalQuestions,
                percentage: mapped.percentage,
              }
            : item,
        );
        return {
          ...current,
          myAttempts: updatedAttempts,
          resultsByAttemptId: nextResultsByAttemptId,
          resultsByExamId: {
            ...current.resultsByExamId,
            [mapped.examId]: mapped,
          },
        };
      });

      return mapped;
    })
    .finally(() => {
      inFlightResults.delete(attemptId);
    });

  inFlightResults.set(attemptId, req);
  return req;
}

export async function performSubmitAttempt(attemptId, answersInput, { token, baseUrl } = {}) {
  if (!attemptId || !isGuid(attemptId)) return null;

  const answers = Array.isArray(answersInput)
    ? answersInput
    : Object.entries(answersInput || {}).map(([questionId, selectedOptionId]) => ({
        questionId,
        selectedOptionId: selectedOptionId ?? null,
      }));

  let dto = null;
  try {
    dto = await submitExamAttemptRequest(attemptId, answers, { token, baseUrl });
  } catch (err) {
    const info = extractExamError(err);
    if (info.code === "alreadySubmitted") {
      const result = await fetchExamAttemptResult(attemptId, { token, force: true, baseUrl }).catch(() => null);
      if (result) return { alreadySubmitted: true, result };
    }
    throw err;
  }

  const mapped = mapExamAttemptResultDto(dto);
  if (!mapped) return null;

  setStore((current) => {
    const prevAttempt = current.attemptsById[attemptId];
    const nextAttemptsById = prevAttempt
      ? {
          ...current.attemptsById,
          [attemptId]: {
            ...prevAttempt,
            isSubmitted: true,
            submittedAtUtc: mapped.submittedAtUtc,
            score: mapped.score,
          },
        }
      : current.attemptsById;

    const updatedAttempts = current.myAttempts.map((item) =>
      item.attemptId === attemptId
        ? {
            ...item,
            submittedAtUtc: mapped.submittedAtUtc,
            finishedAt: mapped.finishedAt,
            isSubmitted: true,
            isExpired: false,
            score: mapped.score,
            totalQuestions: mapped.totalQuestions,
            total: mapped.totalQuestions,
            percentage: mapped.percentage,
          }
        : item,
    );

    return {
      ...current,
      myAttempts: updatedAttempts,
      attemptsById: nextAttemptsById,
      resultsByAttemptId: {
        ...current.resultsByAttemptId,
        [attemptId]: mapped,
      },
      resultsByExamId: {
        ...current.resultsByExamId,
        [mapped.examId]: mapped,
      },
    };
  });

  return mapped;
}

/**
 * امتحانات التواصل ومحاولات المستخدم ونتائجه من AreaTk Backend.
 */
export function useExams() {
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
    fetchExams({ token, currentUserId }).catch(() => {});
    fetchMyExamAttempts({ token }).catch(() => {});
  }, [currentUserId, isAuthLoading, token]);

  const exams = useMemo(() => {
    return snapshot.exams.map((exam) => {
      const detail = snapshot.detailsById[exam.id];
      return detail ? mergeExamWithDetail(exam, detail) : exam;
    });
  }, [snapshot.detailsById, snapshot.exams]);

  const doneExams = useMemo(() => {
    const map = new Map(exams.map((exam) => [exam.id, exam]));
    const seen = new Set();
    const list = [];

    for (const attempt of snapshot.myAttempts) {
      if (!attempt.isSubmitted || seen.has(attempt.examId)) continue;
      seen.add(attempt.examId);
      const fromCatalog = map.get(attempt.examId);
      if (fromCatalog) {
        list.push(fromCatalog);
      } else {
        list.push(
          mapExamDto(
            {
              id: attempt.examId,
              communityId: attempt.communityId,
              branchId: attempt.branchId,
              latestVersionId: attempt.examVersionId,
              versionNumber: attempt.versionNumber,
              title: attempt.title,
              durationMinutes: attempt.durationMinutes,
              questionCount: attempt.totalQuestions,
              createdAtUtc: attempt.startedAtUtc,
            },
            { currentUserId },
          ),
        );
      }
    }
    return list;
  }, [currentUserId, exams, snapshot.myAttempts]);

  const findExam = useCallback(
    (id) => {
      if (!id) return null;
      const detail = snapshot.detailsById[id];
      const base = snapshot.exams.find((e) => e.id === id) ?? null;
      if (detail && base) return mergeExamWithDetail(base, detail);
      if (detail) return detail;
      if (base) return base;
      const attempt = snapshot.myAttempts.find((a) => a.examId === id);
      if (!attempt) return null;
      return mapExamDto(
        {
          id: attempt.examId,
          communityId: attempt.communityId,
          branchId: attempt.branchId,
          latestVersionId: attempt.examVersionId,
          versionNumber: attempt.versionNumber,
          title: attempt.title,
          durationMinutes: attempt.durationMinutes,
          questionCount: attempt.totalQuestions,
          createdAtUtc: attempt.startedAtUtc,
        },
        { currentUserId },
      );
    },
    [currentUserId, snapshot.detailsById, snapshot.exams, snapshot.myAttempts],
  );

  const attemptsForExam = useCallback(
    (examId) => snapshot.myAttempts.filter((item) => item.examId === examId),
    [snapshot.myAttempts],
  );

  const reload = useCallback(
    (filters = {}) => fetchExams({ ...filters, token, currentUserId, force: true }),
    [currentUserId, token],
  );

  const reloadAttempts = useCallback(
    () => fetchMyExamAttempts({ token, force: true }),
    [token],
  );

  const loadExamDetail = useCallback(
    (examId, { force = false } = {}) =>
      fetchExamDetail(examId, { token, currentUserId, force }),
    [currentUserId, token],
  );

  const startAttempt = useCallback(
    (examId) => performStartAttempt(examId, { token }),
    [token],
  );

  const loadAttemptDetail = useCallback(
    (attemptId, { force = false } = {}) =>
      fetchExamAttemptDetail(attemptId, { token, force }),
    [token],
  );

  const submitAttempt = useCallback(
    (attemptId, answers) => performSubmitAttempt(attemptId, answers, { token }),
    [token],
  );

  const loadAttemptResult = useCallback(
    (attemptId, { force = false } = {}) =>
      fetchExamAttemptResult(attemptId, { token, force }),
    [token],
  );

  return {
    exams,
    doneExams,
    myAttempts: snapshot.myAttempts,
    results: snapshot.resultsByExamId,
    attemptsById: snapshot.attemptsById,
    resultsByAttemptId: snapshot.resultsByAttemptId,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    isAttemptsLoading: snapshot.isAttemptsLoading,
    attemptsLoaded: snapshot.attemptsLoaded,
    attemptsError: snapshot.attemptsError,
    isAuthoringSupported: false,
    isStatsSupported: false,
    findExam,
    attemptsForExam,
    reload,
    reloadAttempts,
    loadExamDetail,
    startAttempt,
    loadAttemptDetail,
    submitAttempt,
    loadAttemptResult,
  };
}
