import { useCallback, useEffect, useMemo, useState } from "react";
import { useAuth } from "./useAuth.js";
import { deleteMedia } from "../utils/mediaStore.js";
import { isGuid } from "./useServerCommunities.js";
import {
  createExamRequest,
  deleteExamRequest,
  getAdminAllAttemptsRequest,
  getAdminExamsRequest,
  getExamAttemptByIdRequest,
  getExamAttemptResultRequest,
  getExamAttemptsForAuthorRequest,
  getExamByIdRequest,
  getExamForAuthoringRequest,
  getExamsRequest,
  getMyAuthoredExamsRequest,
  getMyExamAttemptsRequest,
  mapAuthorExamDto,
  mapExamAttemptDetailDto,
  mapExamAttemptResultDto,
  mapExamDto,
  mapMyExamAttemptDto,
  publishExamRequest,
  startExamAttemptRequest,
  submitExamAttemptRequest,
  unpublishExamRequest,
  updateExamRequest,
} from "../api/exams.js";
import { extractExamError } from "../api/examErrors.js";

export const examImages = (exam) => (exam?.questions ?? []).map((question) => question.image).filter(Boolean);

export function deleteImages(ids) {
  (ids ?? []).forEach((id) => deleteMedia(id).catch(() => {}));
}

const INITIAL_STORE = {
  exams: [],
  myAuthoredExams: [],
  detailsById: {},
  authorDetailsById: {},
  myAttempts: [],
  attemptsById: {},
  resultsByAttemptId: {},
  resultsByExamId: {},
  isLoading: true,
  hasLoaded: false,
  error: null,
  isMyAuthoredLoading: false,
  myAuthoredLoaded: false,
  myAuthoredError: null,
  isAttemptsLoading: false,
  attemptsLoaded: false,
  attemptsError: null,
  loadedForKey: null,
  myAuthoredLoadedForKey: null,
};

let store = { ...INITIAL_STORE };
let inFlightExams = null;
let inFlightMyAuthored = null;
let inFlightAttempts = null;
const inFlightDetails = new Map();
const inFlightAuthorDetails = new Map();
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
  inFlightMyAuthored = null;
  inFlightAttempts = null;
  inFlightDetails.clear();
  inFlightAuthorDetails.clear();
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

function upsertAuthoredExamInStore(mapped) {
  if (!mapped) return;
  const publicSummary = { ...mapped };
  delete publicSummary.hasLoadedAuthorDetails;

  setStore((current) => {
    const inMyAuthored = current.myAuthoredExams.some((e) => e.id === mapped.id);
    const nextMyAuthored = inMyAuthored
      ? current.myAuthoredExams.map((e) => (e.id === mapped.id ? mapped : e))
      : [mapped, ...current.myAuthoredExams];

    const isPublished = String(mapped.status).toLowerCase() === "published" && mapped.questionCount > 0;
    const inPublic = current.exams.some((e) => e.id === mapped.id);
    let nextExams = current.exams;
    if (isPublished) {
      nextExams = inPublic
        ? current.exams.map((e) => (e.id === mapped.id ? mergeExamWithDetail(e, publicSummary) : e))
        : [publicSummary, ...current.exams];
    } else if (inPublic) {
      nextExams = current.exams.filter((e) => e.id !== mapped.id);
    }

    const nextDetails = { ...current.detailsById };
    if (isPublished) {
      nextDetails[mapped.id] = publicSummary;
    } else {
      delete nextDetails[mapped.id];
    }

    return {
      ...current,
      exams: nextExams,
      myAuthoredExams: nextMyAuthored,
      detailsById: nextDetails,
      authorDetailsById: {
        ...current.authorDetailsById,
        [mapped.id]: mapped,
      },
    };
  });
}

function removeExamFromStore(examId) {
  setStore((current) => {
    const nextDetails = { ...current.detailsById };
    const nextAuthorDetails = { ...current.authorDetailsById };
    delete nextDetails[examId];
    delete nextAuthorDetails[examId];

    return {
      ...current,
      exams: current.exams.filter((e) => e.id !== examId),
      myAuthoredExams: current.myAuthoredExams.filter((e) => e.id !== examId),
      detailsById: nextDetails,
      authorDetailsById: nextAuthorDetails,
    };
  });
}

function buildResultsByExam(myAttempts, existingResultsByExamId = {}, resultsByAttemptId = {}) {
  const next = { ...existingResultsByExamId };
  const submitted = myAttempts
    .filter((item) => item.isSubmitted && item.resultsVisible !== false && item.score !== null)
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

export async function fetchMyAuthoredExams({
  token,
  currentUserId,
  canAuthor = false,
  force = false,
  baseUrl,
} = {}) {
  if (!token || !canAuthor) {
    setStore((current) => ({
      ...current,
      myAuthoredExams: [],
      isMyAuthoredLoading: false,
      myAuthoredLoaded: true,
      myAuthoredError: null,
      myAuthoredLoadedForKey: null,
    }));
    return [];
  }

  const tokenKey = `${currentUserId || "user"}:${token}`;
  if (!force && store.myAuthoredLoaded && !store.myAuthoredError && store.myAuthoredLoadedForKey === tokenKey) {
    return store.myAuthoredExams;
  }
  if (inFlightMyAuthored) return inFlightMyAuthored;

  setStore((current) => ({
    ...current,
    isMyAuthoredLoading: true,
    myAuthoredError: null,
  }));

  inFlightMyAuthored = getMyAuthoredExamsRequest({ token, baseUrl })
    .then((items) => {
      const list = (Array.isArray(items) ? items : [])
        .map((dto) => mapExamDto(dto, { currentUserId }))
        .filter(Boolean);

      setStore((current) => ({
        ...current,
        myAuthoredExams: list,
        isMyAuthoredLoading: false,
        myAuthoredLoaded: true,
        myAuthoredError: null,
        myAuthoredLoadedForKey: tokenKey,
      }));
      return list;
    })
    .catch((err) => {
      const mappedErr = extractExamError(err);
      setStore((current) => ({
        ...current,
        isMyAuthoredLoading: false,
        myAuthoredLoaded: true,
        myAuthoredError: mappedErr,
        myAuthoredLoadedForKey: tokenKey,
      }));
      throw err;
    })
    .finally(() => {
      inFlightMyAuthored = null;
    });

  return inFlightMyAuthored;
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
        const isPublished = String(mapped.status).toLowerCase() === "published" && mapped.questionCount > 0;
        const exams = exists
          ? current.exams.map((e) => (e.id === examId ? mergeExamWithDetail(e, mapped) : e))
          : isPublished
            ? [mapped, ...current.exams]
            : current.exams;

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

export async function fetchExamForAuthoring(examId, { token, currentUserId, force = false, baseUrl } = {}) {
  if (!examId || !isGuid(examId) || !token) return null;
  if (!force && store.authorDetailsById[examId]?.hasLoadedAuthorDetails) {
    return store.authorDetailsById[examId];
  }
  if (inFlightAuthorDetails.has(examId)) return inFlightAuthorDetails.get(examId);

  const req = getExamForAuthoringRequest(examId, { token, baseUrl })
    .then((dto) => {
      const mapped = mapAuthorExamDto(dto, { currentUserId });
      if (!mapped) return null;
      upsertAuthoredExamInStore(mapped);
      return mapped;
    })
    .finally(() => {
      inFlightAuthorDetails.delete(examId);
    });

  inFlightAuthorDetails.set(examId, req);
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
      maxScore: mapped.maxScore,
      passingScore: mapped.passingScore,
      passed: null,
      resultsVisible: mapped.showResultsImmediately,
      totalQuestions: mapped.totalQuestions,
      total: mapped.totalQuestions,
      percentage: null,
    };

    const bumpAttemptCount = (e) =>
      e.id === examId ? { ...e, attemptCount: Number(e.attemptCount ?? 0) + 1 } : e;

    return {
      ...current,
      exams: current.exams.map(bumpAttemptCount),
      myAuthoredExams: current.myAuthoredExams.map(bumpAttemptCount),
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
                score: mapped.resultsVisible ? mapped.score : null,
                maxScore: mapped.maxScore,
                passingScore: mapped.passingScore,
                passed: mapped.passed,
                resultsVisible: mapped.resultsVisible,
                totalQuestions: mapped.totalQuestions,
                total: mapped.totalQuestions,
                percentage: mapped.resultsVisible ? mapped.percentage : null,
              }
            : item,
        );
        return {
          ...current,
          myAttempts: updatedAttempts,
          resultsByAttemptId: nextResultsByAttemptId,
          resultsByExamId: mapped.resultsVisible
            ? {
                ...current.resultsByExamId,
                [mapped.examId]: mapped,
              }
            : current.resultsByExamId,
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
    : Object.entries(answersInput || {}).map(([questionId, value]) => ({
        questionId,
        selectedOptionId: typeof value === "string" && isGuid(value) ? value : null,
        selectedOptionIds: Array.isArray(value) ? value : null,
        textAnswer: typeof value === "string" && !isGuid(value) ? value : null,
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
            score: mapped.resultsVisible ? mapped.score : null,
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
            score: mapped.resultsVisible ? mapped.score : null,
            maxScore: mapped.maxScore,
            passingScore: mapped.passingScore,
            passed: mapped.passed,
            resultsVisible: mapped.resultsVisible,
            totalQuestions: mapped.totalQuestions,
            total: mapped.totalQuestions,
            percentage: mapped.resultsVisible ? mapped.percentage : null,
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
      resultsByExamId: mapped.resultsVisible
        ? {
            ...current.resultsByExamId,
            [mapped.examId]: mapped,
          }
        : current.resultsByExamId,
    };
  });

  return mapped;
}

/**
 * امتحانات التواصل ومحاولات المستخدم ونتائجه وإدارة الامتحانات من AreaTk Backend.
 */
export function useExams() {
  const { token, user, isChecking, isAdmin, isInstructor, canAuthorExams } = useAuth();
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
    if (isChecking) return;
    fetchExams({ token, currentUserId }).catch(() => {});
    fetchMyExamAttempts({ token }).catch(() => {});
    fetchMyAuthoredExams({ token, currentUserId, canAuthor: canAuthorExams }).catch(() => {});
  }, [canAuthorExams, currentUserId, isChecking, token]);

  const exams = useMemo(() => {
    return snapshot.exams.map((exam) => {
      const detail = snapshot.detailsById[exam.id];
      return detail ? mergeExamWithDetail(exam, detail) : exam;
    });
  }, [snapshot.detailsById, snapshot.exams]);

  const myAuthoredExams = useMemo(() => {
    return snapshot.myAuthoredExams.map((exam) => {
      const detail = snapshot.authorDetailsById[exam.id] ?? snapshot.detailsById[exam.id];
      return detail ? mergeExamWithDetail(exam, detail) : exam;
    });
  }, [snapshot.authorDetailsById, snapshot.detailsById, snapshot.myAuthoredExams]);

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
      const authorDetail = snapshot.authorDetailsById[id];
      const detail = snapshot.detailsById[id];
      const base =
        snapshot.exams.find((e) => e.id === id) ??
        snapshot.myAuthoredExams.find((e) => e.id === id) ??
        null;
      const bestDetail = authorDetail ?? detail;
      if (bestDetail && base) return mergeExamWithDetail(base, bestDetail);
      if (bestDetail) return bestDetail;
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
    [currentUserId, snapshot.authorDetailsById, snapshot.detailsById, snapshot.exams, snapshot.myAttempts, snapshot.myAuthoredExams],
  );

  const attemptsForExam = useCallback(
    (examId) => snapshot.myAttempts.filter((item) => item.examId === examId),
    [snapshot.myAttempts],
  );

  const reload = useCallback(
    (filters = {}) => fetchExams({ ...filters, token, currentUserId, force: true }),
    [currentUserId, token],
  );

  const reloadMyExams = useCallback(
    () => fetchMyAuthoredExams({ token, currentUserId, canAuthor: canAuthorExams, force: true }),
    [canAuthorExams, currentUserId, token],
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

  const loadExamForAuthoring = useCallback(
    (examId, { force = false } = {}) =>
      fetchExamForAuthoring(examId, { token, currentUserId, force }),
    [currentUserId, token],
  );

  const createExam = useCallback(
    async (payload) => {
      const dto = await createExamRequest(payload, { token });
      const mapped = mapAuthorExamDto(dto, { currentUserId });
      upsertAuthoredExamInStore(mapped);
      return mapped;
    },
    [currentUserId, token],
  );

  const updateExam = useCallback(
    async (examId, payload) => {
      const dto = await updateExamRequest(examId, payload, { token });
      const mapped = mapAuthorExamDto(dto, { currentUserId });
      upsertAuthoredExamInStore(mapped);
      return mapped;
    },
    [currentUserId, token],
  );

  const deleteExam = useCallback(
    async (examId) => {
      await deleteExamRequest(examId, { token });
      removeExamFromStore(examId);
    },
    [token],
  );

  const publishExam = useCallback(
    async (examId) => {
      const dto = await publishExamRequest(examId, { token });
      const mapped = mapAuthorExamDto(dto, { currentUserId });
      upsertAuthoredExamInStore(mapped);
      return mapped;
    },
    [currentUserId, token],
  );

  const unpublishExam = useCallback(
    async (examId) => {
      const dto = await unpublishExamRequest(examId, { token });
      const mapped = mapAuthorExamDto(dto, { currentUserId });
      upsertAuthoredExamInStore(mapped);
      return mapped;
    },
    [currentUserId, token],
  );

  const loadExamAttemptsOverview = useCallback(
    (examId) => getExamAttemptsForAuthorRequest(examId, { token }),
    [token],
  );

  const loadAdminExams = useCallback(
    (filters = {}) => getAdminExamsRequest({ ...filters, token }),
    [token],
  );

  const loadAdminAllAttempts = useCallback(
    (filters = {}) => getAdminAllAttemptsRequest({ ...filters, token }),
    [token],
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
    myAuthoredExams,
    doneExams,
    myAttempts: snapshot.myAttempts,
    results: snapshot.resultsByExamId,
    attemptsById: snapshot.attemptsById,
    resultsByAttemptId: snapshot.resultsByAttemptId,
    isLoading: snapshot.isLoading,
    hasLoaded: snapshot.hasLoaded,
    error: snapshot.error,
    isMyAuthoredLoading: snapshot.isMyAuthoredLoading,
    myAuthoredLoaded: snapshot.myAuthoredLoaded,
    myAuthoredError: snapshot.myAuthoredError,
    isAttemptsLoading: snapshot.isAttemptsLoading,
    attemptsLoaded: snapshot.attemptsLoaded,
    attemptsError: snapshot.attemptsError,
    isAuthoringSupported: true,
    canAuthorExams,
    isInstructor,
    isAdmin,
    isStatsSupported: true,
    findExam,
    attemptsForExam,
    reload,
    reloadMyExams,
    reloadAttempts,
    loadExamDetail,
    loadExamForAuthoring,
    createExam,
    updateExam,
    deleteExam,
    publishExam,
    unpublishExam,
    loadExamAttemptsOverview,
    loadAdminExams,
    loadAdminAllAttempts,
    startAttempt,
    loadAttemptDetail,
    submitAttempt,
    loadAttemptResult,
  };
}
