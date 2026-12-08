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
import { useNow } from "../../../hooks/useNow.js";
import { extractExamError, translateExamMessage } from "../../../api/examErrors.js";
import { formatTimeAgo } from "../../../utils/format.js";
import { durationMinutesOf, editExamPath, examPath, percentOf, questionCountOf } from "./examUtils.js";
import "../../Study/Search/Search.css";
import "./Exams.css";

// الوقت المتبقي بصيغة 04:59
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

function ExamRunner({ examId }) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { exams, me } = useOutletContext();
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
  const [actionError, setActionError] = useState("");
  const [answers, setAnswers] = useState({});
  const [isConfirming, setIsConfirming] = useState(false);
  const [reloadNonce, setReloadNonce] = useState(0);

  const autoSubmitAttemptedRef = useRef("");
  const { loadExamDetail, loadAttemptDetail, loadAttemptResult } = exams;

  // تحميل تفاصيل الامتحان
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

  // تحميل تفاصيل المحاولة أو النتيجة عند فتح ?attemptId=...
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
    const answeredCount = questions.filter((q) => answers[q.id] !== undefined && answers[q.id] !== null).length;
    const unansweredCount = questions.length - answeredCount;

    if (!forceSubmit && unansweredCount > 0 && !isConfirming) {
      setIsConfirming(true);
      return;
    }

    setIsSubmitting(true);
    setActionError("");
    try {
      const payload = questions.map((q) => ({
        questionId: q.id,
        selectedOptionId: answers[q.id] ?? null,
      }));
      await exams.submitAttempt(activeAttempt.attemptId, payload);
      setIsConfirming(false);
      if (typeof window !== "undefined") {
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsSubmitting(false);
    }
  }

  // التسليم التلقائي عند انتهاء المؤقّت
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

  async function startNewAttempt() {
    if (isStarting) return;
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

  function remove() {
    if (!exams.isAuthoringSupported) return;
    exams.deleteExam?.(exam.id);
    navigate("/community/exams", { replace: true });
  }

  const intro = (
    <section className="exam-intro" style={{ "--track": community?.color }}>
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
      </div>
    </section>
  );

  // تحميل أو خطأ عند فتح محاولة/نتيجة محددة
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
          icon="search"
          title={t("community.exams.serverErrors.requestFailed")}
          text={translateExamMessage(t, attemptError.formError)}
        >
          <Link to={examPath(exam.id)} className="search-clear">
            {t("community.nav.exams")}
          </Link>
        </EmptyState>
      </>
    );
  }

  // ----- النتيجة والتصحيح -----
  if (requestedAttemptId && activeResult) {
    const percent = percentOf(activeResult);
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
            <p>{t("community.exams.score", { score: activeResult.score, total: activeResult.totalQuestions })}</p>
            <div className="exam-result__actions">
              <button type="button" className="exam-button" disabled={isStarting} onClick={startNewAttempt}>
                <Icon name="reset" size={16} />
                {t(isStarting ? "community.exams.starting" : "community.exams.retake")}
              </button>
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
              chosen={question.selectedOptionId ?? null}
              isReview
            />
          ))}
        </div>
      </>
    );
  }

  // ----- أثناء تقديم محاولة نشطة -----
  if (requestedAttemptId && activeAttempt) {
    const questions = activeAttempt.questions ?? [];
    const answeredCount = questions.filter((q) => answers[q.id] !== undefined && answers[q.id] !== null).length;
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

        {(actionError || isExpired) && (
          <p className="community-disclaimer" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
            {actionError || t("community.exams.serverErrors.expired")}
          </p>
        )}

        <div className="exam-questions">
          {questions.map((question, index) => (
            <ExamQuestion
              key={question.id}
              question={question}
              index={index}
              chosen={answers[question.id] ?? null}
              onChoose={(optionId) => {
                setAnswers((current) => ({ ...current, [question.id]: optionId }));
                setIsConfirming(false);
              }}
            />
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

  // ----- المقدمة وسجل المحاولات -----
  const durationMins = durationMinutesOf(exam);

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
            {t("community.exams.rules.review")}
          </li>
        </ul>

        {actionError && (
          <p className="exam-intro__description" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
            {actionError}
          </p>
        )}

        <div className="exam-start__actions">
          <button type="button" className="exam-button" disabled={isStarting} onClick={startNewAttempt}>
            <Icon name="play" size={16} />
            {t(isStarting ? "community.exams.starting" : "community.exams.start")}
          </button>
          {exam.isMine && exams.isAuthoringSupported ? (
            <>
              <Link to={editExamPath(exam.id)} className="exam-button exam-button--ghost">
                <Icon name="feather" size={16} />
                {t("community.exams.edit")}
              </Link>
              <button type="button" className="exam-button exam-button--danger" onClick={remove}>
                <Icon name="trash" size={16} />
                {t("community.exams.delete")}
              </button>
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
                          ? t("community.exams.score", { score: attempt.score ?? 0, total: attempt.totalQuestions })
                          : t(attemptExpired ? "community.exams.expiredBadge" : "community.exams.inProgressBadge")}{" "}
                        · {formatTimeAgo(attempt.submittedAtUtc || attempt.startedAtUtc, language)}
                      </span>
                    </div>
                    {attempt.isSubmitted ? (
                      <Link to={examPath(exam.id, attempt.attemptId)} className="exam-card__score">
                        {t("community.exams.viewResult")}
                      </Link>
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
