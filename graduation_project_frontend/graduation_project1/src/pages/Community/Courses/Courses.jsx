import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useOutletContext, useSearchParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { PostOrigin } from "../CommunityPostCard/CommunityPostCard.jsx";
import CatalogSearch from "../CatalogSearch/CatalogSearch.jsx";
import CatalogFilters, { ShowMoreButton } from "../CatalogSearch/CatalogFilters.jsx";
import { ExamAuthor } from "../Exams/Exams.jsx";
import { findCommunity } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { translateCourseMessage } from "../../../api/courseErrors.js";
import { formatCount } from "../../../utils/format.js";
import { searchCatalog, sortCatalog } from "../../../utils/catalogSearch.js";
import { usePaged } from "../../../hooks/usePaged.js";
import { useCatalogPlace } from "../../../hooks/useCatalogPlace.js";
import { COURSE_TABS, coursePath, isDraft, lessonCountOf, totalMinutes } from "./courseUtils.js";
import { StudioPanel } from "./CourseStudio.jsx";
import "../Exams/Exams.css";
import "./Courses.css";

// عناوين الدروس وشرحها (حتى البحث يلاقي الدورة من درس فيها)
const lessonTexts = (course) => (course.lessons ?? []).flatMap((lesson) => [lesson.title, lesson.notes]);

/**
 * بطاقة دورة: غلاف بلون المسار، المكان، العنوان، الكاتب، الدروس والمدة والمستوى، وتقدّمي إن سجّلت.
 */
export function CourseCard({ course, me }) {
  const { t, i18n } = useTranslation();
  const { courses } = useOutletContext();
  const serverCommunities = useServerCommunities();
  const community = serverCommunities.findCommunity(course.communityId) ?? findCommunity(course.communityId);
  const author = course.isMine ? me : course.author;
  const isEnrolled = courses.isEnrolled(course.id);
  const percent = courses.percentOf(course);
  const studentCount = Number(course.enrollmentCount ?? course.students ?? 0);

  return (
    <li className="course-card" style={{ "--track": community?.color }}>
      <Link to={coursePath(course.id)} className="course-card__cover" tabIndex={-1} aria-hidden="true">
        <CommunityIcon name={community?.icon ?? course.communityId} size={44} strokeWidth={1.6} />
        <span className="course-card__level">{t(`community.courses.levels.${course.level}`)}</span>
      </Link>

      <div className="course-card__body">
        <PostOrigin
          post={{
            communityId: course.communityId,
            branchId: course.branchId,
            communityNameAr: course.communityNameAr,
            communityNameEn: course.communityNameEn,
            branchNameAr: course.branchNameAr,
            branchNameEn: course.branchNameEn,
          }}
        />

        <Link to={coursePath(course.id)} className="course-card__title" dir="auto">
          {course.title}
        </Link>
        {course.description && (
          <p className="course-card__description" dir="auto">
            {course.description}
          </p>
        )}

        {author?.name && <ExamAuthor author={author} isMine={course.isMine} />}

        <p className="course-card__meta">
          <span>
            <Icon name="play" size={14} />
            {t("community.courses.lessonsCount", { count: lessonCountOf(course) })}
          </span>
          <span>
            <Icon name="clock" size={14} />
            {t("community.exams.minutes", { count: totalMinutes(course) })}
          </span>
          <span>
            <Icon name="users" size={14} />
            {t("community.courses.students", {
              value: formatCount(studentCount, i18n.resolvedLanguage),
            })}
          </span>
        </p>

        {/* تقدّمي بالدورة */}
        {isEnrolled && (
          <div className="course-progress">
            <span className="course-progress__track" aria-hidden="true">
              <span style={{ width: `${percent}%` }} />
            </span>
            <span className="course-progress__label">{t("community.courses.percent", { value: percent })}</span>
          </div>
        )}
      </div>
    </li>
  );
}

/**
 * قسم الدورات: /community/courses (والتبويب بالرابط: ?tab=enrolled أو ?tab=mine)
 */
function Courses() {
  const { t } = useTranslation();
  const { courses, memberships, badges, me } = useOutletContext();
  const [searchParams, setSearchParams] = useSearchParams();
  const [query, setQuery] = useState("");
  const [sort, setSort] = useState("newest");
  const tab = COURSE_TABS.includes(searchParams.get("tab")) ? searchParams.get("tab") : "all";
  const isSearching = query.trim() !== "";

  function changeTab(next) {
    setSearchParams(next === "all" ? {} : { tab: next }, { replace: true });
  }

  const baseCourses =
    tab === "enrolled"
      ? courses.enrolledCourses
      : courses.courses.filter((course) => !isDraft(course)).filter(memberships.isInMyCommunities);

  const tabCourses = baseCourses;
  const place = useCatalogPlace(tabCourses, memberships);
  const placeCourses = place.filtered;
  const results = isSearching
    ? searchCatalog(placeCourses, query, lessonTexts)
    : sortCatalog(placeCourses, sort, totalMinutes);

  const paged = usePaged(results, [tab, query, place.key, sort].join("|"));
  const empty = tab === "enrolled" ? "studio.emptyEnrolled" : "community.courses.empty.all";
  const activeLoading = tab === "enrolled" ? courses.isEnrollmentsLoading && !courses.enrollmentsLoaded : courses.isLoading && !courses.hasLoaded;
  const activeError = tab === "enrolled" ? courses.enrollmentsError ?? courses.error : courses.error;

  return (
    <>
      <StudyHeader title={t("community.nav.courses")}>
        <CatalogSearch
          className="catalog-search--header"
          value={query}
          onChange={setQuery}
          placeholder={t(tab === "mine" ? "studio.searchPlaceholder" : "community.courses.searchPlaceholder")}
        />
        <div className="study-tabs" role="tablist" aria-label={t("studio.tabs.label")}>
          {COURSE_TABS.map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={tab === item}
              className="study-tabs__tab"
              onClick={() => changeTab(item)}
            >
              {t(`studio.tabs.${item}`)}
            </button>
          ))}
        </div>
      </StudyHeader>

      {tab === "mine" ? (
        <StudioPanel query={query} />
      ) : (
        <>
          {!badges.isScholar && (
            <p className="community-disclaimer">
              <Icon name="shield" size={16} />
              <span>
                {t("community.courses.onlyScholars")}{" "}
                <Link to="/community/badges" className="exams-link">
                  {t("community.nav.badges")}
                </Link>
              </span>
            </p>
          )}

          {tabCourses.length > 0 && (
            <CatalogFilters
              {...place.filterProps}
              sort={sort}
              onSort={setSort}
              total={results.length}
              isSearching={isSearching}
            />
          )}

          {activeLoading && tabCourses.length === 0 ? (
            <EmptyState icon="graduation" title={t("community.courses.loading")} />
          ) : activeError && tabCourses.length === 0 ? (
            <EmptyState
              icon="graduation"
              title={t("community.courses.serverErrors.requestFailed")}
              text={translateCourseMessage(t, activeError.formError)}
            >
              <button
                type="button"
                className="search-clear"
                onClick={() => {
                  courses.reload().catch(() => {});
                  courses.reloadEnrollments().catch(() => {});
                }}
              >
                {t("community.courses.retry")}
              </button>
            </EmptyState>
          ) : results.length > 0 ? (
            <>
              <ul className="courses-list">
                {paged.visible.map((course) => (
                  <CourseCard key={course.id} course={course} me={me} />
                ))}
              </ul>
              {paged.hasMore && <ShowMoreButton remaining={paged.remaining} onClick={paged.showMore} />}
            </>
          ) : tabCourses.length > 0 ? (
            <EmptyState
              icon="search"
              title={isSearching ? t("community.search.noResults", { query: query.trim() }) : t("community.catalog.noneHere")}
              text={t("community.search.noResultsText")}
            />
          ) : (
            <EmptyState icon="graduation" title={t(`${empty}.title`)} text={t(`${empty}.text`)} />
          )}
        </>
      )}
    </>
  );
}

export default Courses;
