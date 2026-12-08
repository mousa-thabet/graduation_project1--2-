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

export function mapExamTableJson(tableJson) {
  if (!tableJson) return null;
  if (typeof tableJson === "object" && Array.isArray(tableJson.rows)) {
    return tableJson.rows.length > 0
      ? { rows: tableJson.rows, hasHeader: Boolean(tableJson.hasHeader) }
      : null;
  }
  if (typeof tableJson !== "string" || !tableJson.trim()) return null;
  try {
    const parsed = JSON.parse(tableJson);
    if (parsed && Array.isArray(parsed.rows) && parsed.rows.length > 0) {
      return { rows: parsed.rows, hasHeader: Boolean(parsed.hasHeader) };
    }
  } catch {
    return null;
  }
  return null;
}

export function mapExamOptionDto(dto) {
  if (!dto) return null;
  return {
    id: dto.id,
    displayOrder: Number(dto.displayOrder ?? 0),
    text: dto.text ?? "",
  };
}

export function mapExamQuestionDto(dto) {
  if (!dto) return null;
  const options = Array.isArray(dto.options)
    ? [...dto.options]
        .sort((a, b) => Number(a.displayOrder ?? 0) - Number(b.displayOrder ?? 0))
        .map(mapExamOptionDto)
        .filter(Boolean)
    : [];

  return {
    id: dto.id ?? dto.questionId,
    questionId: dto.questionId ?? dto.id,
    displayOrder: Number(dto.displayOrder ?? 0),
    text: dto.text ?? "",
    imageMediaId: dto.imageMediaId ?? null,
    image: dto.imageMediaId ? `/api/media/${dto.imageMediaId}` : null,
    table: mapExamTableJson(dto.tableJson),
    code: dto.code ?? null,
    options,
  };
}

export function mapExamQuestionResultDto(dto) {
  if (!dto) return null;
  const base = mapExamQuestionDto(dto);
  return {
    ...base,
    id: dto.questionId ?? dto.id,
    questionId: dto.questionId ?? dto.id,
    selectedOptionId: dto.selectedOptionId ?? null,
    correctOptionId: dto.correctOptionId ?? null,
    isCorrect: Boolean(dto.isCorrect),
    explanation: dto.explanation ?? null,
    answeredAtUtc: dto.answeredAtUtc ?? null,
  };
}

export function mapExamDto(dto, { currentUserId } = {}) {
  if (!dto) return null;
  const authorId = dto.authorId ?? null;
  const authorName = dto.authorDisplayName || dto.authorUserName || "";
  const authorHandle = dto.authorUserName || authorId || "";
  const isMine = Boolean(
    currentUserId &&
      authorId &&
      String(authorId).toLowerCase() === String(currentUserId).toLowerCase(),
  );

  const questions = Array.isArray(dto.questions)
    ? [...dto.questions]
        .sort((a, b) => Number(a.displayOrder ?? 0) - Number(b.displayOrder ?? 0))
        .map(mapExamQuestionDto)
        .filter(Boolean)
    : [];

  const questionCount = Number(dto.questionCount ?? questions.length);
  const durationMinutes = Number(dto.durationMinutes ?? dto.duration ?? 0);
  const timestamp = dto.createdAtUtc ?? dto.startedAtUtc;

  return {
    id: dto.id ?? dto.examId,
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
    latestVersionId: dto.latestVersionId ?? dto.examVersionId ?? null,
    versionNumber: Number(dto.versionNumber ?? 1),
    title: dto.title ?? "",
    description: dto.description ?? "",
    duration: durationMinutes,
    durationMinutes,
    questionCount,
    attemptCount: Number(dto.attemptCount ?? 0),
    createdAt: timestamp ? new Date(timestamp).getTime() : 0,
    createdAtUtc: dto.createdAtUtc ?? null,
    updatedAtUtc: dto.updatedAtUtc ?? null,
    questions,
    hasLoadedDetails: Array.isArray(dto.questions),
  };
}

export function mapMyExamAttemptDto(dto) {
  if (!dto) return null;
  const durationMinutes = Number(dto.durationMinutes ?? 0);
  const totalQuestions = Number(dto.totalQuestions ?? 0);
  const score = dto.score === null || dto.score === undefined ? null : Number(dto.score);

  return {
    attemptId: dto.attemptId,
    examId: dto.examId,
    examVersionId: dto.examVersionId,
    versionNumber: Number(dto.versionNumber ?? 1),
    title: dto.title ?? "",
    communityId: dto.communityId,
    branchId: dto.branchId ?? null,
    duration: durationMinutes,
    durationMinutes,
    startedAtUtc: dto.startedAtUtc,
    expiresAtUtc: dto.expiresAtUtc,
    submittedAtUtc: dto.submittedAtUtc ?? null,
    finishedAt: dto.submittedAtUtc ? new Date(dto.submittedAtUtc).getTime() : null,
    isSubmitted: Boolean(dto.isSubmitted),
    isExpired: Boolean(dto.isExpired),
    score,
    totalQuestions,
    total: totalQuestions,
    percentage:
      dto.percentage === null || dto.percentage === undefined ? null : Number(dto.percentage),
  };
}

export function mapExamAttemptDetailDto(dto) {
  if (!dto) return null;
  const durationMinutes = Number(dto.durationMinutes ?? 0);
  const questions = Array.isArray(dto.questions)
    ? [...dto.questions]
        .sort((a, b) => Number(a.displayOrder ?? 0) - Number(b.displayOrder ?? 0))
        .map(mapExamQuestionDto)
        .filter(Boolean)
    : [];

  return {
    attemptId: dto.attemptId,
    examId: dto.examId,
    examVersionId: dto.examVersionId,
    versionNumber: Number(dto.versionNumber ?? 1),
    title: dto.title ?? "",
    description: dto.description ?? "",
    duration: durationMinutes,
    durationMinutes,
    startedAtUtc: dto.startedAtUtc,
    expiresAtUtc: dto.expiresAtUtc,
    submittedAtUtc: dto.submittedAtUtc ?? null,
    isSubmitted: Boolean(dto.isSubmitted),
    isExpired: Boolean(dto.isExpired),
    score: dto.score === null || dto.score === undefined ? null : Number(dto.score),
    totalQuestions: Number(dto.totalQuestions ?? questions.length),
    questions,
  };
}

export function mapExamAttemptResultDto(dto) {
  if (!dto) return null;
  const durationMinutes = Number(dto.durationMinutes ?? 0);
  const questions = Array.isArray(dto.questions)
    ? [...dto.questions]
        .sort((a, b) => Number(a.displayOrder ?? 0) - Number(b.displayOrder ?? 0))
        .map(mapExamQuestionResultDto)
        .filter(Boolean)
    : [];
  const totalQuestions = Number(dto.totalQuestions ?? questions.length);

  return {
    attemptId: dto.attemptId,
    examId: dto.examId,
    examVersionId: dto.examVersionId,
    versionNumber: Number(dto.versionNumber ?? 1),
    title: dto.title ?? "",
    description: dto.description ?? "",
    duration: durationMinutes,
    durationMinutes,
    startedAtUtc: dto.startedAtUtc,
    expiresAtUtc: dto.expiresAtUtc,
    submittedAtUtc: dto.submittedAtUtc ?? null,
    finishedAt: dto.submittedAtUtc ? new Date(dto.submittedAtUtc).getTime() : Date.now(),
    isSubmitted: true,
    score: Number(dto.score ?? 0),
    totalQuestions,
    total: totalQuestions,
    percentage: Number(dto.percentage ?? 0),
    questions,
  };
}

export function getExamsRequest({ communityId, branchId, search, token, signal, baseUrl } = {}) {
  const qs = buildQuery({ communityId, branchId, search });
  return apiRequest(`/api/exams${qs}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function getExamByIdRequest(examId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/exams/${encodeURIComponent(examId)}`, {
    method: "GET",
    token,
    skipUnauthorizedHandler: !token,
    signal,
    baseUrl,
  });
}

export function startExamAttemptRequest(examId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/exams/${encodeURIComponent(examId)}/start`, {
    method: "POST",
    token,
    signal,
    baseUrl,
  });
}

export function getMyExamAttemptsRequest({ token, signal, baseUrl } = {}) {
  return apiRequest("/api/exams/attempts/my", {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function getExamAttemptByIdRequest(attemptId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/exams/attempts/${encodeURIComponent(attemptId)}`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}

export function submitExamAttemptRequest(attemptId, answers = [], { token, signal, baseUrl } = {}) {
  const normalizedAnswers = (Array.isArray(answers) ? answers : []).map((item) => ({
    questionId: item.questionId,
    selectedOptionId: item.selectedOptionId ?? null,
  }));

  return apiRequest(`/api/exams/attempts/${encodeURIComponent(attemptId)}/submit`, {
    method: "POST",
    body: { answers: normalizedAnswers },
    token,
    signal,
    baseUrl,
  });
}

export function getExamAttemptResultRequest(attemptId, { token, signal, baseUrl } = {}) {
  return apiRequest(`/api/exams/attempts/${encodeURIComponent(attemptId)}/result`, {
    method: "GET",
    token,
    signal,
    baseUrl,
  });
}
