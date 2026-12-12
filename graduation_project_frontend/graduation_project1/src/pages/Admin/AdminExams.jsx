import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import Icon from "../../components/Icon/Icon.jsx";
import { useAuth } from "../../hooks/useAuth.js";
import {
  deleteExamRequest,
  getAdminAllAttemptsRequest,
  getAdminExamsRequest,
  publishExamRequest,
  unpublishExamRequest,
} from "../../api/exams.js";
import { extractExamError, translateExamMessage } from "../../api/examErrors.js";
import { formatTimeAgo } from "../../utils/format.js";
import { AdminHeader } from "./AdminShared.jsx";
import { CREATE_EXAM_PATH, editExamPath, examAttemptsPath, examPath } from "../Community/Exams/examUtils.js";
import "./Admin.css";

function AdminExams() {
  const { t, i18n } = useTranslation();
  const { token } = useAuth();
  const language = i18n.resolvedLanguage;

  const [tab, setTab] = useState("exams");
  const [statusFilter, setStatusFilter] = useState("all");
  const [search, setSearch] = useState("");
  const [examsList, setExamsList] = useState([]);
  const [attemptsList, setAttemptsList] = useState([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [confirmDeleteId, setConfirmDeleteId] = useState(null);

  const loadData = useCallback(async () => {
    if (!token) return;
    setIsLoading(true);
    setError("");
    try {
      const [loadedExams, loadedAttempts] = await Promise.all([
        getAdminExamsRequest({
          status: statusFilter === "all" ? undefined : statusFilter,
          search: search.trim() || undefined,
          token,
        }),
        getAdminAllAttemptsRequest({
          search: search.trim() || undefined,
          token,
        }),
      ]);
      setExamsList(Array.isArray(loadedExams) ? loadedExams : []);
      setAttemptsList(Array.isArray(loadedAttempts) ? loadedAttempts : []);
    } catch (err) {
      setError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsLoading(false);
    }
  }, [search, statusFilter, t, token]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleTogglePublish(exam) {
    setBusyId(exam.id);
    setError("");
    try {
      const isDraft = String(exam.status).toLowerCase() === "draft";
      if (isDraft) {
        await publishExamRequest(exam.id, { token });
      } else {
        await unpublishExamRequest(exam.id, { token });
      }
      await loadData();
    } catch (err) {
      setError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setBusyId(null);
    }
  }

  async function handleDelete(examId) {
    setBusyId(examId);
    setError("");
    try {
      await deleteExamRequest(examId, { token });
      setConfirmDeleteId(null);
      await loadData();
    } catch (err) {
      setError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setBusyId(null);
    }
  }

  return (
    <>
      <AdminHeader
        title={t("admin.exams.title")}
        text={t("admin.exams.text")}
      />

      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: "12px", flexWrap: "wrap", marginBottom: "16px" }}>
        <div style={{ display: "flex", gap: "8px", flexWrap: "wrap" }}>
          <button
            type="button"
            className={`admin-filter__chip ${tab === "exams" ? "is-active" : ""}`}
            onClick={() => setTab("exams")}
          >
            {t("admin.exams.tabs.exams")} <span className="admin-filter__count">{examsList.length}</span>
          </button>
          <button
            type="button"
            className={`admin-filter__chip ${tab === "attempts" ? "is-active" : ""}`}
            onClick={() => setTab("attempts")}
          >
            {t("admin.exams.tabs.attempts")} <span className="admin-filter__count">{attemptsList.length}</span>
          </button>
        </div>

        <Link to={CREATE_EXAM_PATH} className="admin-button">
          <Icon name="plus" size={16} />
          {t("community.nav.createExam")}
        </Link>
      </div>

      <div style={{ display: "flex", gap: "10px", flexWrap: "wrap", marginBottom: "16px", alignItems: "center" }}>
        <div className="admin-field" style={{ minWidth: "240px", flex: 1 }}>
          <input
            type="search"
            value={search}
            placeholder={t("admin.exams.searchPlaceholder")}
            aria-label={t("admin.exams.searchPlaceholder")}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        {tab === "exams" && (
          <div style={{ display: "flex", gap: "6px" }}>
            {["all", "Published", "Draft"].map((statusOpt) => (
              <button
                key={statusOpt}
                type="button"
                className={`admin-filter__chip ${statusFilter === statusOpt ? "is-active" : ""}`}
                onClick={() => setStatusFilter(statusOpt)}
              >
                {t(`community.exams.status.${statusOpt.toLowerCase()}`)}
              </button>
            ))}
          </div>
        )}
      </div>

      {error && (
        <p className="admin-form__error" role="alert" style={{ marginBottom: "12px" }}>
          {error}
        </p>
      )}

      {isLoading ? (
        <p className="admin-panel__empty">{t("community.exams.loading")}</p>
      ) : tab === "exams" ? (
        examsList.length === 0 ? (
          <p className="admin-panel__empty">{t("admin.exams.emptyExams")}</p>
        ) : (
          <div className="admin-list">
            {examsList.map((exam) => {
              const isDraft = String(exam.status).toLowerCase() === "draft";
              const isBusy = busyId === exam.id;
              return (
                <article key={exam.id} className="admin-panel" style={{ display: "flex", flexDirection: "column", gap: "10px" }}>
                  <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "8px", flexWrap: "wrap" }}>
                    <div>
                      <strong dir="auto" style={{ fontSize: "16px" }}>{exam.title}</strong>
                      <div style={{ fontSize: "13px", color: "var(--color-text-muted)", marginTop: "4px" }}>
                        {exam.authorDisplayName || exam.authorUserName} (@{exam.authorUserName}) ·{" "}
                        {language === "ar" ? exam.communityNameAr : exam.communityNameEn} ·{" "}
                        {exam.questionCount} {t("community.exams.questionsWord")} · {exam.durationMinutes}m ·{" "}
                        {t("community.exams.attemptCount", { value: exam.attemptCount ?? 0 })}
                      </div>
                    </div>
                    <span className={`admin-status ${isDraft ? "admin-status--neutral" : "admin-status--good"}`}>
                      {t(`community.exams.status.${isDraft ? "draft" : "published"}`)}
                    </span>
                  </div>

                  <div style={{ display: "flex", gap: "8px", flexWrap: "wrap" }}>
                    <Link to={examPath(exam.id)} className="admin-button admin-button--ghost">
                      {t("admin.reports.open")}
                    </Link>
                    <Link to={editExamPath(exam.id)} className="admin-button admin-button--ghost">
                      {t("community.exams.edit")}
                    </Link>
                    <Link to={examAttemptsPath(exam.id)} className="admin-button admin-button--ghost">
                      {t("community.exams.viewAttempts")}
                    </Link>
                    <button
                      type="button"
                      className="admin-button admin-button--ghost"
                      disabled={isBusy}
                      onClick={() => handleTogglePublish(exam)}
                    >
                      {t(isDraft ? "community.exams.publishAction" : "community.exams.unpublishAction")}
                    </button>
                    {confirmDeleteId === exam.id ? (
                      <>
                        <button
                          type="button"
                          className="admin-button admin-button--bad"
                          disabled={isBusy}
                          onClick={() => handleDelete(exam.id)}
                        >
                          {t("community.exams.confirmDelete")}
                        </button>
                        <button
                          type="button"
                          className="admin-button admin-button--ghost"
                          disabled={isBusy}
                          onClick={() => setConfirmDeleteId(null)}
                        >
                          {t("admin.cancel")}
                        </button>
                      </>
                    ) : (
                      <button
                        type="button"
                        className="admin-button admin-button--bad"
                        disabled={isBusy}
                        onClick={() => setConfirmDeleteId(exam.id)}
                      >
                        {t("community.exams.delete")}
                      </button>
                    )}
                  </div>
                </article>
              );
            })}
          </div>
        )
      ) : attemptsList.length === 0 ? (
        <p className="admin-panel__empty">{t("admin.exams.emptyAttempts")}</p>
      ) : (
        <div className="admin-list">
          {attemptsList.map((attempt) => (
            <article key={attempt.attemptId} className="admin-panel" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "12px", flexWrap: "wrap" }}>
              <div>
                <strong dir="auto">{attempt.examTitle}</strong>
                <div style={{ fontSize: "13px", color: "var(--color-text-muted)", marginTop: "4px" }}>
                  {attempt.studentDisplayName || attempt.studentUserName} (@{attempt.studentUserName}) · v{attempt.versionNumber} ·{" "}
                  {attempt.isSubmitted
                    ? `${attempt.score ?? 0} / ${attempt.maxScore} (${Math.round(attempt.percentage ?? 0)}%)`
                    : t(attempt.isExpired ? "community.exams.expiredBadge" : "community.exams.inProgressBadge")}
                  {" · "}
                  {formatTimeAgo(attempt.submittedAtUtc || attempt.startedAtUtc, language)}
                </div>
              </div>
              {attempt.isSubmitted && (
                <Link to={examPath(attempt.examId, attempt.attemptId)} className="admin-button">
                  {t("community.exams.viewResult")}
                </Link>
              )}
            </article>
          ))}
        </div>
      )}
    </>
  );
}

export default AdminExams;
