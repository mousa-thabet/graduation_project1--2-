import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useOutletContext, useSearchParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import Avatar from "../../../components/Avatar/Avatar.jsx";
import { UserBadges } from "../../../components/UserBadge/UserBadge.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { TypeTabs } from "../PostList/PostList.jsx";
import { PostOrigin } from "../CommunityPostCard/CommunityPostCard.jsx";
import CatalogSearch from "../CatalogSearch/CatalogSearch.jsx";
import CatalogFilters, { ShowMoreButton } from "../CatalogSearch/CatalogFilters.jsx";
import { findCommunity } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { extractExamError, translateExamMessage } from "../../../api/examErrors.js";
import { communityProfilePath } from "../../../data/communityPeople.js";
import { formatTimeAgo } from "../../../utils/format.js";
import { searchCatalog, sortCatalog } from "../../../utils/catalogSearch.js";
import { usePaged } from "../../../hooks/usePaged.js";
import { useCatalogPlace } from "../../../hooks/useCatalogPlace.js";
import {
  CREATE_EXAM_PATH,
  durationMinutesOf,
  editExamPath,
  examAttemptsPath,
  examPath,
  questionCountOf,
} from "./examUtils.js";
import "../../Study/Search/Search.css";
import "./Exams.css";

const TABS = ["all", "done"];
const AUTHOR_TABS = [...TABS, "mine"];

export function ExamAuthor({ author, isMine }) {
  const to = isMine ? "/community/profile" : communityProfilePath(author.handle);

  return (
    <Link to={to} className="exam-author">
      <span className="exam-author__avatar" aria-hidden="true">
        <Avatar person={author} />
      </span>
      <strong dir="auto">{author.name}</strong>
      <UserBadges badges={author.badges} size={15} />
    </Link>
  );
}

export function ExamCard({ exam, result, me, showManageActions = false, onPublishToggle, onDelete, busyId }) {
  const { t, i18n } = useTranslation();
  const serverCommunities = useServerCommunities();
  const community = serverCommunities.findCommunity(exam.communityId) ?? findCommunity(exam.communityId);
  const author = exam.isMine ? me : exam.author;
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  const isDraft = String(exam.status).toLowerCase() === "draft";
  const isBusy = busyId === exam.id;

  return (
    <li className="exam-card" style={{ "--track": community?.color }}>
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
        {showManageActions && (
          <span className={`exam-status-badge ${isDraft ? "is-draft" : "is-published"}`}>
            {t(`community.exams.status.${isDraft ? "draft" : "published"}`)}
          </span>
        )}
      </div>

      <Link to={examPath(exam.id)} className="exam-card__title" dir="auto">
        {exam.title}
      </Link>
      {exam.description && (
        <p className="exam-card__description" dir="auto">
          {exam.description}
        </p>
      )}

      <div className="exam-card__footer">
        {author?.name && <ExamAuthor author={author} isMine={exam.isMine} />}

        <span className="exam-card__meta">
          <Icon name="checkSquare" size={14} />
          {t("community.exams.questionsCount", { count: questionCountOf(exam) })}
          <span aria-hidden="true">·</span>
          <Icon name="clock" size={14} />
          {t("community.exams.minutes", { count: durationMinutesOf(exam) })}
          {typeof exam.totalPoints === "number" && exam.totalPoints > 0 && (
            <>
              <span aria-hidden="true">·</span>
              {t("community.exams.pointsLabel", { count: exam.totalPoints })}
            </>
          )}
          {showManageActions && (
            <>
              <span aria-hidden="true">·</span>
              {t("community.exams.attemptCount", { value: exam.attemptCount ?? 0 })}
            </>
          )}
          {exam.createdAt > 0 && (
            <>
              <span aria-hidden="true">·</span>
              {formatTimeAgo(exam.createdAt, i18n.resolvedLanguage)}
            </>
          )}
        </span>

        {!showManageActions && (
          result && result.resultsVisible !== false ? (
            <Link to={examPath(exam.id, result.attemptId)} className="exam-card__score">
              {t("community.exams.score", {
                score: result.score,
                total: result.maxScore ?? result.total ?? result.totalQuestions ?? questionCountOf(exam),
              })}
            </Link>
          ) : (
            <Link to={examPath(exam.id)} className="exam-card__start">
              {t("community.exams.start")}
            </Link>
          )
        )}
      </div>

      {showManageActions && (
        <div className="exam-card__manage-actions">
          <Link to={editExamPath(exam.id)} className="exam-button exam-button--ghost exam-button--sm">
            <Icon name="feather" size={14} />
            {t("community.exams.edit")}
          </Link>
          <Link to={examAttemptsPath(exam.id)} className="exam-button exam-button--ghost exam-button--sm">
            <Icon name="chart" size={14} />
            {t("community.exams.viewAttempts")}
          </Link>
          <button
            type="button"
            className="exam-button exam-button--ghost exam-button--sm"
            disabled={isBusy}
            onClick={() => onPublishToggle?.(exam)}
          >
            <Icon name={isDraft ? "send" : "eyeOff"} size={14} />
            {t(isDraft ? "community.exams.publishAction" : "community.exams.unpublishAction")}
          </button>
          {confirmingDelete ? (
            <>
              <button
                type="button"
                className="exam-button exam-button--danger exam-button--sm"
                disabled={isBusy}
                onClick={() => {
                  setConfirmingDelete(false);
                  onDelete?.(exam.id);
                }}
              >
                {t("community.exams.confirmDelete")}
              </button>
              <button
                type="button"
                className="exam-button exam-button--ghost exam-button--sm"
                disabled={isBusy}
                onClick={() => setConfirmingDelete(false)}
              >
                {t("community.exams.form.cancel")}
              </button>
            </>
          ) : (
            <button
              type="button"
              className="exam-button exam-button--danger exam-button--sm"
              disabled={isBusy}
              onClick={() => setConfirmingDelete(true)}
            >
              <Icon name="trash" size={14} />
              {t("community.exams.delete")}
            </button>
          )}
        </div>
      )}
    </li>
  );
}

function CreateExamButton() {
  const { t } = useTranslation();

  return (
    <Link to={CREATE_EXAM_PATH} className="exams-create">
      <span className="exams-create__icon" aria-hidden="true">
        <Icon name="filePen" size={22} />
      </span>
      <span>
        <strong>{t("community.exams.create")}</strong>
        {t("community.exams.createText")}
      </span>
    </Link>
  );
}

const examTexts = (exam) => [
  exam.title,
  exam.description,
  ...(exam.questions ?? []).flatMap((question) => [
    question.text,
    ...(question.options ?? []).map((option) => (typeof option === "string" ? option : option.text)),
  ]),
];

function Exams() {
  const { t } = useTranslation();
  const { exams, memberships, me } = useOutletContext();
  const [searchParams, setSearchParams] = useSearchParams();
  const tabs = exams.canAuthorExams ? AUTHOR_TABS : TABS;
  const requestedTab = searchParams.get("tab");
  const tab = tabs.includes(requestedTab) ? requestedTab : "all";
  const [query, setQuery] = useState("");
  const [sort, setSort] = useState("newest");
  const [statusFilter, setStatusFilter] = useState("all");
  const [actionError, setActionError] = useState("");
  const [busyId, setBusyId] = useState(null);
  const isSearching = query.trim() !== "";

  const myAuthoredFiltered =
    statusFilter === "all"
      ? exams.myAuthoredExams
      : exams.myAuthoredExams.filter((exam) => String(exam.status).toLowerCase() === statusFilter);

  const tabExams =
    tab === "done"
      ? exams.doneExams
      : tab === "mine"
        ? myAuthoredFiltered
        : exams.exams.filter(memberships.isInMyCommunities);

  const place = useCatalogPlace(tabExams, memberships);
  const baseList = tab === "mine" ? tabExams : place.filtered;
  const results = isSearching
    ? searchCatalog(baseList, query, examTexts)
    : sortCatalog(baseList, sort, durationMinutesOf);

  const paged = usePaged(results, [tab, query, tab === "mine" ? statusFilter : place.key, sort].join("|"));

  function changeTab(next) {
    setActionError("");
    setSearchParams(next === "all" ? {} : { tab: next }, { replace: true });
  }

  async function handlePublishToggle(exam) {
    setBusyId(exam.id);
    setActionError("");
    try {
      const isDraft = String(exam.status).toLowerCase() === "draft";
      if (isDraft) {
        await exams.publishExam(exam.id);
      } else {
        await exams.unpublishExam(exam.id);
      }
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setBusyId(null);
    }
  }

  async function handleDelete(examId) {
    setBusyId(examId);
    setActionError("");
    try {
      await exams.deleteExam(examId);
    } catch (err) {
      setActionError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setBusyId(null);
    }
  }

  const emptyKey = tab === "all" ? "empty" : `empty${tab === "done" ? "Done" : "Mine"}`;
  const activeLoading =
    tab === "done"
      ? exams.isAttemptsLoading && !exams.attemptsLoaded
      : tab === "mine"
        ? exams.isMyAuthoredLoading && !exams.myAuthoredLoaded
        : exams.isLoading && !exams.hasLoaded;
  const activeError =
    tab === "done"
      ? exams.attemptsError ?? exams.error
      : tab === "mine"
        ? exams.myAuthoredError
        : exams.error;

  return (
    <>
      <StudyHeader title={t("community.nav.exams")}>
        <CatalogSearch
          className="catalog-search--header"
          value={query}
          onChange={setQuery}
          placeholder={t("community.exams.searchPlaceholder")}
        />
        <TypeTabs value={tab} onChange={changeTab} tabs={tabs} />
      </StudyHeader>

      {tab === "mine" && exams.canAuthorExams && (
        <div style={{ display: "flex", flexDirection: "column", gap: "12px", marginBottom: "16px" }}>
          <CreateExamButton />
          <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: "10px", flexWrap: "wrap" }}>
            <div style={{ display: "flex", gap: "8px", flexWrap: "wrap" }}>
              {["all", "published", "draft"].map((statusOption) => (
                <button
                  key={statusOption}
                  type="button"
                  className={`builder-chip ${statusFilter === statusOption ? "is-active" : ""}`}
                  onClick={() => setStatusFilter(statusOption)}
                >
                  {t(`community.exams.status.${statusOption}`)}
                </button>
              ))}
            </div>
            {exams.isAdmin && (
              <Link to="/admin/exams" className="exam-button exam-button--ghost exam-button--sm">
                <Icon name="shield" size={14} />
                {t("community.exams.openAdminManage")}
              </Link>
            )}
          </div>
        </div>
      )}

      {actionError && (
        <p className="exam-error" role="alert" style={{ marginBottom: "12px" }}>
          {actionError}
        </p>
      )}

      {tab !== "mine" && tabExams.length > 0 && (
        <CatalogFilters
          {...place.filterProps}
          sort={sort}
          onSort={setSort}
          total={results.length}
          isSearching={isSearching}
        />
      )}

      {activeLoading && tabExams.length === 0 ? (
        <EmptyState icon="checkSquare" title={t("community.exams.loading")} />
      ) : activeError && tabExams.length === 0 ? (
        <EmptyState
          icon="checkSquare"
          title={t("community.exams.serverErrors.requestFailed")}
          text={translateExamMessage(t, activeError.formError)}
        >
          <button
            type="button"
            className="search-clear"
            onClick={() => {
              if (tab === "mine") {
                exams.reloadMyExams().catch(() => {});
              } else {
                exams.reload().catch(() => {});
                exams.reloadAttempts().catch(() => {});
              }
            }}
          >
            {t("community.exams.retry")}
          </button>
        </EmptyState>
      ) : results.length > 0 ? (
        <>
          <ul className="exams-list">
            {paged.visible.map((exam) => (
              <ExamCard
                key={exam.id}
                exam={exam}
                result={exams.results[exam.id]}
                me={me}
                showManageActions={tab === "mine"}
                onPublishToggle={handlePublishToggle}
                onDelete={handleDelete}
                busyId={busyId}
              />
            ))}
          </ul>
          {paged.hasMore && <ShowMoreButton remaining={paged.remaining} onClick={paged.showMore} />}
        </>
      ) : tabExams.length > 0 ? (
        <EmptyState
          icon="search"
          title={isSearching ? t("community.search.noResults", { query: query.trim() }) : t("community.catalog.noneHere")}
          text={t("community.search.noResultsText")}
        >
          {tab !== "mine" && place.isFiltered && (
            <button type="button" className="search-clear" onClick={place.filterProps.onClear}>
              {t("community.catalog.clearFilters")}
            </button>
          )}
        </EmptyState>
      ) : (
        <EmptyState
          icon="checkSquare"
          title={t(`community.exams.${emptyKey}.title`)}
          text={t(`community.exams.${emptyKey}.text`)}
        />
      )}
    </>
  );
}

export default Exams;
