import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useOutletContext, useParams, useSearchParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { PostOrigin } from "../CommunityPostCard/CommunityPostCard.jsx";
import { ExamAuthor } from "./Exams.jsx";
import ExamQuestion from "./ExamQuestion.jsx";
import ReportButton from "../ReportButton/ReportButton.jsx";
import { findCommunity } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { useAuth } from "../../../hooks/useAuth.js";
import { useNow } from "../../../hooks/useNow.js";
import { extractExamError, translateExamMessage } from "../../../api/examErrors.js";
import { formatTimeAgo } from "../../../utils/format.js";
import {
  durationMinutesOf,
  editExamPath,
  examAttemptsPath,
  examPath,
  percentOf,
  questionCountOf,
} from "./examUtils.js";
import "../../Study/Search/Search.css";
import "./Exams.css";

function formatClock(milliseconds) {
  const seconds = Math.max(0, Math.ceil(milliseconds / 1000));
  const minutes = String(Math.floor(seconds / 60)).padStart(2, "0");
  return `${minutes}:${String(seconds % 60).padStart(2, "0")}`;
}

function resultLevel(percent) {
  if (percent >= 85) return "excellent";
  if (percent >= 50) return "good";
  return "retry";
}

function answersStorageKey(attemptId) {
  return `areatk-exam-answers-${attemptId}`;
}

function loadSavedAnswers(attemptId) {
  if (!attemptId || typeof window === "undefined") return {};
  try {
    const raw = sessionStorage.getItem(answersStorageKey(attemptId));
    return raw ? JSON.parse(raw) || {} : {};
  } catch {
    return {};
  }
}

function isQuestionAnswered(question, value) {
  if (question.type === "MultipleSelect") {
    return Array.isArray(value) && value.length > 0;
  }
  if (question.type === "ShortAnswer") {
    return typeof value === "string" && value.trim().length > 0;
  }
  return value !== undefined && value !== null && value !== "";
}

function ExamRunner({ examId }) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { exams, me } = useOutletContext();
  const { isLoggedIn, isAdmin } = useAuth();
  const serverCommunities = useServerCommunities();
  const language = i18n.resolvedLanguage;

  const requestedAttemptId = searchParams.get("attemptId") || "";
  const exam = exams.findExam(examId);
  const attempts = exams.attemptsForExam(examId);

  const [detailLoading, setDetailLoading] = useState(true);
  const [detailError, setDetailError] = useState(null);
  const [attemptLoading, setAttemptLoading] = useState(false);
  const [attemptError, setAttemptError] = useState(null);
  const [isStarting, setIsStarting] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isManaging, setIsManaging] = useState(false);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [actionError, setActionError] = useState("");
  const [answers, setAnswers] = useState(() => loadSavedAnswers(requestedAttemptId));
  const [activeIndex, setActiveIndex] = useState(0);
  const [isConfirming, setIsConfirming] = useState(false);
  const [reloadNonce, setReloadNonce] = useState(0);

  const autoSubmitAttemptedRef = useRef("");
  const questionRefs = useRef({});
  const { loadExamDetail, loadAttemptDetail, loadAttemptResult } = exams;

  useEffect(() => {
    setAnswers(loadSavedAnswers(requestedAttemptId));
    setActiveIndex(0);
  }, [requestedAttemptId]);

  useEffect(() => {
    if (!requestedAttemptId || typeof window === "undefined") return;
    try {
      sessionStorage.setItem(answersStorageKey(requestedAttemptId), JSON.stringify(answers));
    } catch {
      // Ignore storage quota errors
    }
  }, [answers, requestedAttemptId]);

  useEffect(() => {
    if (!examId) return;
    let active = true;
    setDetailLoading(true);
    setDetailError(null);

    loadExamDetail(examId, { force: reloadNonce > 0 })
      .catch((err) => {
        if (!active) return;
        setDetailError(extractExamError(err));
      })
      .finally(() => {
        if (active) setDetailLoading(false);
      });

    return () => {
      active = false;
    };
  }, [examId, loadExamDetail, reloadNonce]);

  const activeResult = requestedAttemptId ? exams.resultsByAttemptId[requestedAttemptId] ?? null : null;
  const activeAttempt = requestedAttemptId ? exams.attemptsById[requestedAttemptId] ?? null : null;
  const knownSummary = requestedAttemptId
    ? attempts.find((a) => a.attemptId === requestedAttemptId) ?? null
    : null;

  useEffect(() => {
    if (!requestedAttemptId) {
      setAttemptError(null);
      setAttemptLoading(false);
      return;
    }

    let active = true;
    setAttemptError(null);

    const loadRequested = async () => {
      if (knownSummary?.isSubmitted) {
        if (activeResult) return;
        setAttemptLoading(true);
        await loadAttemptResult(requestedAttemptId);
        return;
      }

      if (activeResult) return;

      if (activeAttempt) {
        if (activeAttempt.isSubmitted) {
          setAttemptLoading(true);
          await loadAttemptResult(requestedAttemptId);
        }
        return;
      }

      setAttemptLoading(true);
      const detail = await loadAttemptDetail(requestedAttemptId);
      if (detail?.isSubmitted) {
        await loadAttemptResult(requestedAttemptId);
      }
    };

    loadRequested()
      .catch((err) => {
        if (!active) return;
        setAttemptError(extractExamError(err));
      })
      .finally(() => {
        if (active) setAttemptLoading(false);
      });

    return () => {
      active = false;
    };
  }, [activeAttempt, activeResult, knownSummary?.isSubmitted, loadAttemptDetail, loadAttemptResult, requestedAttemptId]);

  const isRunning = Boolean(
    requestedAttemptId &&
      activeAttempt &&
      !activeAttempt.isSubmitted &&
      !activeResult &&
      !activeAttempt.isExpired,
  );
  const now = useNow(isRunning);
  const deadline = activeAttempt?.expiresAtUtc ? new Date(activeAttempt.expiresAtUtc).getTime() : null;
  const timeLeft = deadline ? deadline - now : 0;

  async function submitCurrentAttempt({ forceSubmit = false } = {}) {
    if (!activeAttempt || isSubmitting) return;
    const questions = activeAttempt.questions ?? [];
    const answeredCount = questions.filter((q) => isQuestionAnswered(q, answers[q.id])).length;
    const unansweredCount = questions.length - answeredCount;

    if (!forceSubmit && unansweredCount > 0 && !isConfirming) {
      setIsConfirming(true);
      return;
    }

    setIsSubmitting(true);
    setActionError("");
    try {
      const payload = questions.map((q) => {
        const value = answers[q.id];
        if (q.type === "MultipleSelect") {
          return {
            questionId: q.id,
            selectedOptionIds: Array.isArray(value) ? value : [],
          };
        }
        if (q.type === "ShortAnswer") {
          return {
            questionId: q.id,
            textAnswer: typeof value === "string" ? value : null,
          };
        }
        return {
          questionId: q.id,
          selectedOptionId: value ?? null,
        };
      });

      await exams.submitAttempt(activeAttempt.attemptId, payload);
      if (typeof window !== "undefined") {
        sessionStorage.removeItem(answersStorageKey(activeAttempt.attemptId));
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
      setIsConfirming(false);
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsSubmitting(false);
    }
  }

  useEffect(() => {
    if (!isRunning || timeLeft > 0 || !activeAttempt) return;
    if (autoSubmitAttemptedRef.current === activeAttempt.attemptId) return;
    autoSubmitAttemptedRef.current = activeAttempt.attemptId;
    submitCurrentAttempt({ forceSubmit: true });
  });

  if (detailLoading && !exam) {
    return (
      <>
        <StudyHeader title={t("community.nav.exams")} backTo="/community/exams" />
        <EmptyState icon="checkSquare" title={t("community.exams.loadingExam")} />
      </>
    );
  }

  if (!exam) {
    const isNotFound = !detailError || detailError.status === 404 || detailError.status === 400;
    return (
      <>
        <StudyHeader title={t("community.exams.notFound")} backTo="/community/exams" />
        <EmptyState
          icon="search"
          title={isNotFound ? t("community.exams.notFound") : t("community.exams.serverErrors.requestFailed")}
          text={isNotFound ? t("community.exams.notFoundText") : translateExamMessage(t, detailError.formError)}
        >
          {isNotFound ? (
            <Link to="/community/exams" className="search-clear">
              {t("community.nav.exams")}
            </Link>
          ) : (
            <button type="button" className="search-clear" onClick={() => setReloadNonce((n) => n + 1)}>
              {t("community.exams.retry")}
            </button>
          )}
        </EmptyState>
      </>
    );
  }

  const community = serverCommunities.findCommunity(exam.communityId) ?? findCommunity(exam.communityId);
  const author = exam.isMine ? me : exam.author;
  const canManage = Boolean((exam.isMine && exams.canAuthorExams) || isAdmin);
  const isDraft = String(exam.status).toLowerCase() === "draft";
  const nowMs = Date.now();
  const startsMs = exam.startsAtUtc ? new Date(exam.startsAtUtc).getTime() : null;
  const endsMs = exam.endsAtUtc ? new Date(exam.endsAtUtc).getTime() : null;
  const notStartedYet = Boolean(startsMs && nowMs < startsMs);
  const scheduleEnded = Boolean(endsMs && nowMs > endsMs);
  const maxAttemptsReached = Boolean(exam.maxAttempts && attempts.length >= exam.maxAttempts);

  async function startNewAttempt() {
    if (isStarting || !isLoggedIn) return;
    setIsStarting(true);
    setActionError("");
    setAttemptError(null);
    setAnswers({});
    setIsConfirming(false);
    try {
      const started = await exams.startAttempt(exam.id);
      if (started?.attemptId) {
        autoSubmitAttemptedRef.current = "";
        setSearchParams({ attemptId: started.attemptId }, { replace: true });
        if (typeof window !== "undefined") {
          window.scrollTo({ top: 0, behavior: "smooth" });
        }
      }
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsStarting(false);
    }
  }

  async function togglePublish() {
    if (!canManage || isManaging) return;
    setIsManaging(true);
    setActionError("");
    try {
      if (isDraft) {
        await exams.publishExam(exam.id);
      } else {
        await exams.unpublishExam(exam.id);
      }
      await loadExamDetail(exam.id, { force: true });
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsManaging(false);
    }
  }

  async function remove() {
    if (!canManage || isManaging) return;
    setIsManaging(true);
    setActionError("");
    try {
      await exams.deleteExam(exam.id);
      navigate("/community/exams?tab=mine", { replace: true });
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
      setIsManaging(false);
    }
  }

  function jumpToQuestion(idx) {
    setActiveIndex(idx);
    const el = questionRefs.current[idx];
    if (el) {
      el.scrollIntoView({ behavior: "smooth", block: "center" });
    }
  }

  const intro = (
    <section className="exam-intro" style={{ "--track": community?.color }}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "8px", flexWrap: "wrap" }}>
        <PostOrigin
          post={{
            communityId: exam.communityId,
            branchId: exam.branchId,
            communityNameAr: exam.communityNameAr,
            communityNameEn: exam.communityNameEn,
            branchNameAr: exam.branchNameAr,
            branchNameEn: exam.branchNameEn,
          }}
        />
        {canManage && (
          <span className={`exam-status-badge ${isDraft ? "is-draft" : "is-published"}`}>
            {t(`community.exams.status.${isDraft ? "draft" : "published"}`)}
          </span>
        )}
      </div>
      <h2 className="exam-intro__title" dir="auto">
        {exam.title}
      </h2>
      {exam.description && (
        <p className="exam-intro__description" dir="auto">
          {exam.description}
        </p>
      )}
      <div className="exam-intro__meta">
        {author?.name && <ExamAuthor author={author} isMine={exam.isMine} />}
        <span>
          <Icon name="checkSquare" size={14} />
          {t("community.exams.questionsCount", { count: questionCountOf(exam) })}
        </span>
        <span>
          <Icon name="clock" size={14} />
          {t("community.exams.minutes", { count: durationMinutesOf(exam) })}
        </span>
        {typeof exam.totalPoints === "number" && exam.totalPoints > 0 && (
          <span>{t("community.exams.pointsLabel", { count: exam.totalPoints })}</span>
        )}
        {typeof exam.passingScore === "number" && (
          <span>{t("community.exams.passingScoreLabel", { score: exam.passingScore })}</span>
        )}
        {exam.courseTitle && (
          <span>
            <Icon name="graduation" size={14} />
            {exam.courseTitle}
          </span>
        )}
      </div>
    </section>
  );

  if (requestedAttemptId && attemptLoading && !activeResult && !activeAttempt) {
    return (
      <>
        <StudyHeader title={exam.title} backTo="/community/exams" />
        {intro}
        <EmptyState icon="checkSquare" title={t("community.exams.loadingResult")} />
      </>
    );
  }

  if (requestedAttemptId && attemptError && !activeResult && !activeAttempt) {
    return (
      <>
        <StudyHeader title={exam.title} backTo={examPath(exam.id)} />
        {intro}
        <EmptyState
          icon={attemptError.status === 403 ? "lock" : "search"}
          title={t(attemptError.status === 403 ? "community.exams.resultsHiddenTitle" : "community.exams.serverErrors.requestFailed")}
          text={translateExamMessage(t, attemptError.formError)}
        >
          <Link to={examPath(exam.id)} className="search-clear">
            {t("community.nav.exams")}
          </Link>
        </EmptyState>
      </>
    );
  }

  if (requestedAttemptId && activeResult) {
    if (activeResult.resultsVisible === false) {
      return (
        <>
          <StudyHeader title={exam.title} backTo={examPath(exam.id)} />
          {intro}
          <EmptyState
            icon="lock"
            title={t("community.exams.resultsHiddenTitle")}
            text={t("community.exams.resultsHiddenText")}
          >
            <Link to={examPath(exam.id)} className="search-clear">
              {t("community.exams.historyTitle")}
            </Link>
          </EmptyState>
        </>
      );
    }

    const percent = percentOf({
      score: activeResult.score,
      total: activeResult.maxScore ?? activeResult.totalQuestions,
      percentage: activeResult.percentage,
    });
    const level = resultLevel(percent);

    return (
      <>
        <StudyHeader title={exam.title} backTo="/community/exams" />
        {intro}

        {actionError && (
          <p className="community-disclaimer" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
            {actionError}
          </p>
        )}

        <section className={`exam-result is-${level}`}>
          <div className="exam-result__ring" style={{ "--percent": percent }}>
            <strong>{percent}%</strong>
          </div>
          <div className="exam-result__text">
            <h2>{t(`community.exams.result.${level}`)}</h2>
            <p>
              {t("community.exams.score", {
                score: activeResult.score,
                total: activeResult.maxScore ?? activeResult.totalQuestions,
              })}
              {typeof activeResult.passed === "boolean" && (
                <span className={`exam-pass-badge ${activeResult.passed ? "is-pass" : "is-fail"}`}>
                  {t(`community.exams.${activeResult.passed ? "passed" : "failed"}`)}
                </span>
              )}
            </p>
            {activeResult.correctAnswersVisible === false && (
              <p className="exam-intro__description">{t("community.exams.answersHiddenNote")}</p>
            )}
            <div className="exam-result__actions">
              {!maxAttemptsReached && !scheduleEnded && !isDraft && (
                <button type="button" className="exam-button" disabled={isStarting} onClick={startNewAttempt}>
                  <Icon name="reset" size={16} />
                  {t(isStarting ? "community.exams.starting" : "community.exams.retake")}
                </button>
              )}
              <Link to={examPath(exam.id)} className="exam-button exam-button--ghost">
                {t("community.exams.historyTitle")}
              </Link>
            </div>
          </div>
        </section>

        <h2 className="exam-section-title">{t("community.exams.review")}</h2>
        <div className="exam-questions">
          {(activeResult.questions ?? []).map((question, index) => (
            <ExamQuestion
              key={question.id}
              question={question}
              index={index}
              chosen={
                question.type === "MultipleSelect"
                  ? question.selectedOptionIds
                  : question.type === "ShortAnswer"
                    ? question.textAnswer
                    : question.selectedOptionId ?? null
              }
              isReview
              correctAnswersVisible={activeResult.correctAnswersVisible !== false}
            />
          ))}
        </div>
      </>
    );
  }

  if (requestedAttemptId && activeAttempt) {
    const questions = activeAttempt.questions ?? [];
    const answeredCount = questions.filter((q) => isQuestionAnswered(q, answers[q.id])).length;
    const unansweredCount = questions.length - answeredCount;
    const isExpired = Boolean(activeAttempt.isExpired || timeLeft <= 0);
    const isLow = timeLeft <= 60 * 1000;

    return (
      <>
        <StudyHeader title={exam.title} backTo={examPath(exam.id)}>
          <div className="exam-bar">
            <span className={`exam-bar__timer ${isLow ? "is-low" : ""}`} role="timer" aria-label={t("community.exams.timeLeft")}>
              <Icon name="clock" size={16} />
              {formatClock(timeLeft)}
            </span>
            <span className="exam-bar__progress">
              {t("community.exams.answered", { count: answeredCount, total: questions.length })}
            </span>
            <span className="exam-bar__track" aria-hidden="true">
              <span style={{ width: `${questions.length > 0 ? (answeredCount / questions.length) * 100 : 0}%` }} />
            </span>
          </div>
        </StudyHeader>

        {questions.length > 1 && (
          <nav className="exam-nav-map" aria-label={t("community.exams.builder.questionsPanel")}>
            <div className="exam-nav-map__pills">
              {questions.map((q, idx) => {
                const answered = isQuestionAnswered(q, answers[q.id]);
                return (
                  <button
                    key={q.id}
                    type="button"
                    className={`exam-nav-map__pill ${answered ? "is-answered" : ""} ${idx === activeIndex ? "is-current" : ""}`}
                    onClick={() => jumpToQuestion(idx)}
                  >
                    {idx + 1}
                  </button>
                );
              })}
            </div>
            <div className="exam-nav-map__arrows">
              <button
                type="button"
                className="builder-chip"
                disabled={activeIndex <= 0}
                onClick={() => jumpToQuestion(Math.max(0, activeIndex - 1))}
              >
                {t("community.exams.prevQuestion")}
              </button>
              <button
                type="button"
                className="builder-chip"
                disabled={activeIndex >= questions.length - 1}
                onClick={() => jumpToQuestion(Math.min(questions.length - 1, activeIndex + 1))}
              >
                {t("community.exams.nextQuestion")}
              </button>
            </div>
          </nav>
        )}

        {(actionError || isExpired) && (
          <p className="community-disclaimer" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
            {actionError || t("community.exams.serverErrors.expired")}
          </p>
        )}

        <div className="exam-questions">
          {questions.map((question, index) => (
            <div
              key={question.id}
              ref={(el) => {
                questionRefs.current[index] = el;
              }}
              onFocusCapture={() => setActiveIndex(index)}
            >
              <ExamQuestion
                question={question}
                index={index}
                chosen={answers[question.id] ?? null}
                onChoose={(value) => {
                  setAnswers((current) => ({ ...current, [question.id]: value }));
                  setIsConfirming(false);
                  setActiveIndex(index);
                }}
              />
            </div>
          ))}
        </div>

        <div className="exam-submit">
          {isConfirming && (
            <p className="exam-submit__warning" role="alert">
              {t("community.exams.confirm", { count: unansweredCount })}
            </p>
          )}
          <div style={{ display: "flex", gap: "10px", justifyContent: "center", flexWrap: "wrap" }}>
            <button
              type="button"
              className="exam-button"
              disabled={isSubmitting}
              onClick={() => submitCurrentAttempt({ forceSubmit: false })}
            >
              <Icon name="send" size={16} />
              {isSubmitting
                ? t("community.exams.submitting")
                : t(isConfirming ? "community.exams.submitAnyway" : "community.exams.submit")}
            </button>
            {isExpired && (
              <button
                type="button"
                className="exam-button exam-button--ghost"
                disabled={isStarting}
                onClick={startNewAttempt}
              >
                <Icon name="reset" size={16} />
                {t("community.exams.retake")}
              </button>
            )}
          </div>
        </div>
      </>
    );
  }

  const durationMins = durationMinutesOf(exam);
  const startBlockedReason = isDraft
    ? t("community.exams.draftCannotStart")
    : notStartedYet
      ? t("community.exams.startsAtNotice", { date: new Date(exam.startsAtUtc).toLocaleString(language) })
      : scheduleEnded
        ? t("community.exams.endedNotice")
        : maxAttemptsReached
          ? t("community.exams.maxAttemptsNotice", { count: exam.maxAttempts })
          : "";

  return (
    <>
      <StudyHeader title={exam.title} backTo="/community/exams" />
      {intro}

      <section className="exam-start">
        <ul className="exam-start__rules">
          <li>
            <Icon name="checkSquare" size={16} />
            {t("community.exams.rules.choose")}
          </li>
          <li>
            <Icon name="clock" size={16} />
            {t("community.exams.rules.time", { count: durationMins })}
          </li>
          <li>
            <Icon name="eye" size={16} />
            {t(exam.showResultsImmediately ? "community.exams.rules.review" : "community.exams.rules.reviewLater")}
          </li>
          {exam.maxAttempts && (
            <li>
              <Icon name="reset" size={16} />
              {t("community.exams.rules.attemptsLimit", { used: attempts.length, max: exam.maxAttempts })}
            </li>
          )}
        </ul>

        {startBlockedReason && (
          <p className="exam-intro__description" role="status" style={{ fontWeight: 600 }}>
            {startBlockedReason}
          </p>
        )}

        {actionError && (
          <p className="exam-intro__description" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
            {actionError}
          </p>
        )}

        <div className="exam-start__actions">
          {!isLoggedIn ? (
            <Link to="/login" className="exam-button">
              {t("community.exams.loginToStart")}
            </Link>
          ) : (
            <button
              type="button"
              className="exam-button"
              disabled={isStarting || Boolean(startBlockedReason)}
              onClick={startNewAttempt}
            >
              <Icon name="play" size={16} />
              {t(isStarting ? "community.exams.starting" : "community.exams.start")}
            </button>
          )}

          {canManage ? (
            <>
              <Link to={editExamPath(exam.id)} className="exam-button exam-button--ghost">
                <Icon name="feather" size={16} />
                {t("community.exams.edit")}
              </Link>
              <Link to={examAttemptsPath(exam.id)} className="exam-button exam-button--ghost">
                <Icon name="chart" size={16} />
                {t("community.exams.viewAttempts")}
              </Link>
              <button
                type="button"
                className="exam-button exam-button--ghost"
                disabled={isManaging}
                onClick={togglePublish}
              >
                <Icon name={isDraft ? "send" : "eyeOff"} size={16} />
                {t(isDraft ? "community.exams.publishAction" : "community.exams.unpublishAction")}
              </button>
              {confirmDelete ? (
                <>
                  <button type="button" className="exam-button exam-button--danger" disabled={isManaging} onClick={remove}>
                    {t("community.exams.confirmDelete")}
                  </button>
                  <button
                    type="button"
                    className="exam-button exam-button--ghost"
                    disabled={isManaging}
                    onClick={() => setConfirmDelete(false)}
                  >
                    {t("community.exams.form.cancel")}
                  </button>
                </>
              ) : (
                <button
                  type="button"
                  className="exam-button exam-button--danger"
                  disabled={isManaging}
                  onClick={() => setConfirmDelete(true)}
                >
                  <Icon name="trash" size={16} />
                  {t("community.exams.delete")}
                </button>
              )}
            </>
          ) : (
            !exam.isMine && <ReportButton targetType="exam" targetId={exam.id} title={exam.title} />
          )}
        </div>
      </section>

      {attempts.length > 0 && (
        <section className="course-lessons" aria-labelledby="exam-history-title">
          <h2 id="exam-history-title" className="exam-section-title">
            {t("community.exams.historyTitle")}
          </h2>
          <ol>
            {attempts.map((attempt, idx) => {
              const attemptExpired =
                !attempt.isSubmitted &&
                (attempt.isExpired || new Date(attempt.expiresAtUtc).getTime() <= Date.now());
              return (
                <li key={attempt.attemptId}>
                  <div className="course-lessons__item" style={{ justifyContent: "space-between", gap: "12px" }}>
                    <div style={{ display: "flex", alignItems: "center", gap: "10px", minWidth: 0, flex: 1 }}>
                      <span className={`course-lessons__number ${attempt.isSubmitted ? "is-done" : ""}`}>
                        {attempt.isSubmitted ? <Icon name="check" size={14} strokeWidth={3} /> : idx + 1}
                      </span>
                      <span className="course-lessons__title" dir="auto">
                        {attempt.isSubmitted
                          ? attempt.resultsVisible === false
                            ? t("community.exams.submittedPendingBadge")
                            : t("community.exams.score", {
                                score: attempt.score ?? 0,
                                total: attempt.maxScore ?? attempt.totalQuestions,
                              })
                          : t(attemptExpired ? "community.exams.expiredBadge" : "community.exams.inProgressBadge")}{" "}
                        · {formatTimeAgo(attempt.submittedAtUtc || attempt.startedAtUtc, language)}
                      </span>
                    </div>
                    {attempt.isSubmitted ? (
                      attempt.resultsVisible !== false && (
                        <Link to={examPath(exam.id, attempt.attemptId)} className="exam-card__score">
                          {t("community.exams.viewResult")}
                        </Link>
                      )
                    ) : !attemptExpired ? (
                      <Link to={examPath(exam.id, attempt.attemptId)} className="exam-card__start">
                        {t("community.exams.resumeAttempt")}
                      </Link>
                    ) : null}
                  </div>
                </li>
              );
            })}
          </ol>
        </section>
      )}
    </>
  );
}

function ExamTake() {
  const { examId } = useParams();
  return <ExamRunner key={examId} examId={examId} />;
}

export default ExamTake;
