import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useOutletContext, useParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { extractExamError, translateExamMessage } from "../../../api/examErrors.js";
import { formatTimeAgo } from "../../../utils/format.js";
import { examPath } from "./examUtils.js";
import "./Exams.css";
import "./ExamStats.css";

function ExamAttemptsPage() {
  const { t, i18n } = useTranslation();
  const { examId } = useParams();
  const { exams } = useOutletContext();
  const language = i18n.resolvedLanguage;

  const [overview, setOverview] = useState(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState(null);

  const { loadExamAttemptsOverview } = exams;

  useEffect(() => {
    if (!examId || !exams.canAuthorExams) {
      setIsLoading(false);
      return;
    }

    let active = true;
    setIsLoading(true);
    setError(null);

    loadExamAttemptsOverview(examId)
      .then((data) => {
        if (active) setOverview(data);
      })
      .catch((err) => {
        if (active) setError(extractExamError(err));
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [examId, exams.canAuthorExams, loadExamAttemptsOverview]);

  if (!exams.canAuthorExams) {
    return (
      <>
        <StudyHeader title={t("community.exams.viewAttempts")} backTo="/community/exams" />
        <EmptyState icon="lock" title={t("community.exams.lockedTitle")} text={t("community.exams.onlyAuthors")} />
      </>
    );
  }

  if (isLoading) {
    return (
      <>
        <StudyHeader title={t("community.exams.viewAttempts")} backTo={examPath(examId)} />
        <EmptyState icon="chart" title={t("community.exams.loading")} />
      </>
    );
  }

  if (error || !overview) {
    return (
      <>
        <StudyHeader title={t("community.exams.viewAttempts")} backTo={examPath(examId)} />
        <EmptyState
          icon={error?.status === 403 ? "lock" : "search"}
          title={t("community.exams.serverErrors.requestFailed")}
          text={translateExamMessage(t, error?.formError)}
        />
      </>
    );
  }

  return (
    <>
      <StudyHeader title={`${overview.title} · ${t("community.exams.viewAttempts")}`} backTo={examPath(examId)} />

      <section className="exam-stats" aria-labelledby="author-stats-title">
        <h2 id="author-stats-title" className="exam-stats__title">
          <Icon name="chart" size={18} />
          {t("community.exams.stats.title")}
        </h2>

        <div className="exam-stats__numbers">
          <div className="exam-stats__number">
            <strong>{overview.totalAttempts}</strong>
            <span>{t("community.exams.stats.takers")}</span>
          </div>
          <div className="exam-stats__number">
            <strong>{Math.round(overview.averagePercentage ?? 0)}%</strong>
            <span>{t("community.exams.stats.average")}</span>
          </div>
          <div className="exam-stats__number">
            <strong>{overview.passRate !== null && overview.passRate !== undefined ? `${Math.round(overview.passRate)}%` : "—"}</strong>
            <span>{t("community.exams.stats.passRate")}</span>
          </div>
        </div>

        {overview.questionStats?.length > 0 && (
          <>
            <h3 className="exam-stats__subtitle">{t("community.exams.stats.perQuestion")}</h3>
            <ol className="exam-stats__questions">
              {overview.questionStats.map((q) => (
                <li key={q.questionId} className="exam-stats__question">
                  <div className="exam-stats__question-head">
                    <span className="exam-stats__question-number">
                      {t("community.exams.questionNumber", { number: q.displayOrder })}
                    </span>
                    <span className="exam-card__meta">
                      {t("community.exams.pointsLabel", { count: q.points })}
                    </span>
                  </div>
                  <p className="exam-stats__question-text" dir="auto">
                    {q.text}
                  </p>
                  <div className="exam-stats__rate">
                    <span className="exam-stats__rate-track" aria-hidden="true">
                      <span style={{ width: `${q.correctRate}%` }} />
                    </span>
                    <span>{t("community.exams.stats.correctRate", { value: Math.round(q.correctRate) })}</span>
                  </div>
                </li>
              ))}
            </ol>
          </>
        )}
      </section>

      <section className="course-lessons" aria-labelledby="student-attempts-heading" style={{ marginTop: "16px" }}>
        <h2 id="student-attempts-heading" className="exam-section-title">
          {t("community.exams.studentAttemptsTitle")} ({overview.attempts?.length ?? 0})
        </h2>

        {!overview.attempts?.length ? (
          <EmptyState icon="users" title={t("community.exams.noStudentAttempts")} />
        ) : (
          <ol>
            {overview.attempts.map((attempt, idx) => (
              <li key={attempt.attemptId}>
                <div className="course-lessons__item" style={{ justifyContent: "space-between", gap: "12px", flexWrap: "wrap" }}>
                  <div style={{ display: "flex", alignItems: "center", gap: "10px", minWidth: 0, flex: 1 }}>
                    <span className={`course-lessons__number ${attempt.isSubmitted ? "is-done" : ""}`}>
                      {attempt.isSubmitted ? <Icon name="check" size={14} strokeWidth={3} /> : idx + 1}
                    </span>
                    <div style={{ minWidth: 0 }}>
                      <strong dir="auto" style={{ display: "block" }}>
                        {attempt.studentDisplayName || attempt.studentUserName} (@{attempt.studentUserName})
                      </strong>
                      <span className="exam-card__meta">
                        v{attempt.versionNumber} ·{" "}
                        {attempt.isSubmitted
                          ? `${attempt.score ?? 0} / ${attempt.maxScore} (${Math.round(attempt.percentage ?? 0)}%)`
                          : t(attempt.isExpired ? "community.exams.expiredBadge" : "community.exams.inProgressBadge")}
                        {" · "}
                        {formatTimeAgo(attempt.submittedAtUtc || attempt.startedAtUtc, language)}
                      </span>
                    </div>
                  </div>
                  <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
                    {typeof attempt.passed === "boolean" && (
                      <span className={`exam-pass-badge ${attempt.passed ? "is-pass" : "is-fail"}`}>
                        {t(`community.exams.${attempt.passed ? "passed" : "failed"}`)}
                      </span>
                    )}
                    {attempt.isSubmitted && (
                      <Link to={examPath(examId, attempt.attemptId)} className="exam-card__score">
                        {t("community.exams.viewResult")}
                      </Link>
                    )}
                  </div>
                </div>
              </li>
            ))}
          </ol>
        )}
      </section>
    </>
  );
}

export default ExamAttemptsPage;
