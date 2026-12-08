import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useOutletContext, useParams, useSearchParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { PostOrigin } from "../CommunityPostCard/CommunityPostCard.jsx";
import { ExamAuthor } from "../Exams/Exams.jsx";
import ReportButton from "../ReportButton/ReportButton.jsx";
import { findCommunity } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { useMediaUrl } from "../../../hooks/useMediaUrl.js";
import { extractCourseError, translateCourseMessage } from "../../../api/courseErrors.js";
import { formatCount } from "../../../utils/format.js";
import {
  STUDIO_PATH,
  coursePath,
  editCoursePath,
  isCourseReady,
  isDraft,
  lessonCountOf,
  totalMinutes,
} from "./courseUtils.js";
import "../../Study/Search/Search.css";
import "../Exams/Exams.css";
import "./Courses.css";
import "./CourseStudio.css";

/**
 * مشغّل الدرس: الفيديو (من الخادم / IndexedDB) أو بطاقة "درس مكتوب"، والشرح تحته.
 */
function LessonPlayer({ lesson, number }) {
  const { t } = useTranslation();
  const { url, isLoading } = useMediaUrl(lesson.video?.mediaId);

  return (
    <section className="lesson-player">
      {lesson.video ? (
        url ? (
          <video key={url} className="lesson-player__video" src={url} controls playsInline />
        ) : (
          <div className="lesson-player__screen">
            <Icon name="video" size={34} />
            <p>{t(isLoading ? "community.courses.videoLoading" : "community.courses.videoMissing")}</p>
          </div>
        )
      ) : (
        <div className="lesson-player__screen">
          <Icon name="book" size={34} />
          <p>{t("community.courses.textLesson")}</p>
        </div>
      )}

      <h2 className="lesson-player__title" dir="auto">
        <span>{t("community.courses.lessonNumber", { number })}</span>
        {lesson.title}
      </h2>
      {lesson.notes && (
        <p className="lesson-player__notes" dir="auto">
          {lesson.notes}
        </p>
      )}
    </section>
  );
}

/**
 * صفحة دورة: /community/courses/:courseId?lesson=...
 * معلومات الدورة والدروس والتسجيل والتقدّم الفعلي من AreaTk Backend.
 */
function CourseView() {
  const { t, i18n } = useTranslation();
  const { courseId } = useParams();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { courses, me } = useOutletContext();
  const serverCommunities = useServerCommunities();

  const [detailLoading, setDetailLoading] = useState(true);
  const [detailError, setDetailError] = useState(null);
  const [isEnrolling, setIsEnrolling] = useState(false);
  const [isSavingProgress, setIsSavingProgress] = useState(false);
  const [actionError, setActionError] = useState("");
  const [reloadNonce, setReloadNonce] = useState(0);

  const course = courses.findCourse(courseId);
  const isEnrolled = course ? courses.isEnrolled(course.id) : false;

  const { loadCourseDetail, loadCourseProgress } = courses;

  useEffect(() => {
    if (!courseId) return;
    let active = true;
    setDetailLoading(true);
    setDetailError(null);

    loadCourseDetail(courseId, { force: reloadNonce > 0 })
      .catch((err) => {
        if (!active) return;
        setDetailError(extractCourseError(err));
      })
      .finally(() => {
        if (active) setDetailLoading(false);
      });

    return () => {
      active = false;
    };
  }, [courseId, loadCourseDetail, reloadNonce]);

  useEffect(() => {
    if (!courseId || !isEnrolled) return;
    loadCourseProgress(courseId).catch(() => {});
  }, [courseId, isEnrolled, loadCourseProgress]);

  if (detailLoading && (!course || !course.hasLoadedDetails)) {
    return (
      <>
        <StudyHeader title={course?.title || t("community.nav.courses")} backTo="/community/courses" />
        <EmptyState icon="graduation" title={t("community.courses.loadingCourse")} />
      </>
    );
  }

  if (!course) {
    const isNotFound = !detailError || detailError.status === 404 || detailError.status === 400;
    return (
      <>
        <StudyHeader title={t("community.courses.notFound")} backTo="/community/courses" />
        <EmptyState
          icon="graduation"
          title={isNotFound ? t("community.courses.notFound") : t("community.courses.serverErrors.requestFailed")}
          text={isNotFound ? t("community.courses.notFoundText") : translateCourseMessage(t, detailError.formError)}
        >
          {isNotFound ? (
            <Link to="/community/courses" className="search-clear">
              {t("community.nav.courses")}
            </Link>
          ) : (
            <button type="button" className="search-clear" onClick={() => setReloadNonce((n) => n + 1)}>
              {t("community.courses.retry")}
            </button>
          )}
        </EmptyState>
      </>
    );
  }

  const community = serverCommunities.findCommunity(course.communityId) ?? findCommunity(course.communityId);
  const author = course.isMine ? me : course.author;
  const percent = courses.percentOf(course);
  const lessons = course.lessons ?? [];
  const requestedLessonId = searchParams.get("lesson");

  const lessonIndex =
    lessons.length === 0
      ? -1
      : Math.max(
          0,
          lessons.findIndex((item) =>
            requestedLessonId ? item.id === requestedLessonId : !courses.isLessonDone(course.id, item.id),
          ),
        );
  const lesson = lessonIndex >= 0 ? lessons[lessonIndex] : null;
  const nextLesson = lessonIndex >= 0 ? lessons[lessonIndex + 1] : null;
  const isDone = lesson ? courses.isLessonDone(course.id, lesson.id) : false;

  async function handleEnroll() {
    if (isEnrolling || isEnrolled) return;
    setIsEnrolling(true);
    setActionError("");
    try {
      await courses.enroll(course.id);
    } catch (err) {
      setActionError(translateCourseMessage(t, extractCourseError(err).formError));
    } finally {
      setIsEnrolling(false);
    }
  }

  async function finishLesson() {
    if (!lesson || isDone || isSavingProgress) return;
    setIsSavingProgress(true);
    setActionError("");
    try {
      await courses.completeLesson(course.id, lesson.id);
      if (nextLesson) navigate(coursePath(course.id, nextLesson.id), { replace: true });
    } catch (err) {
      setActionError(translateCourseMessage(t, extractCourseError(err).formError));
    } finally {
      setIsSavingProgress(false);
    }
  }

  function remove() {
    if (!courses.isAuthoringSupported) return;
    courses.deleteCourse?.(course.id);
    navigate(STUDIO_PATH, { replace: true, state: { toast: t("studio.toasts.deleted") } });
  }

  const draft = course.isMine && isDraft(course);
  const studentCount = Number(course.enrollmentCount ?? course.students ?? 0);

  return (
    <>
      <StudyHeader title={course.title} backTo={course.isMine ? STUDIO_PATH : "/community/courses"} />

      {draft && (
        <div className="course-draft" role="status">
          <Icon name="lock" size={16} />
          <span>{t("studio.draftBanner")}</span>
          {courses.isAuthoringSupported &&
            (isCourseReady(course) ? (
              <button
                type="button"
                className="course-draft__action"
                onClick={() => courses.setCourseStatus?.(course.id, "published")}
              >
                <Icon name="send" size={14} />
                {t("studio.draftBannerAction")}
              </button>
            ) : (
              <Link to={editCoursePath(course.id)} className="course-draft__action">
                <Icon name="feather" size={14} />
                {t("studio.actions.edit")}
              </Link>
            ))}
        </div>
      )}

      <section className="course-hero" style={{ "--track": community?.color }}>
        <span className="course-hero__icon" aria-hidden="true">
          <CommunityIcon name={community?.icon ?? course.communityId} size={30} />
        </span>
        <div className="course-hero__text">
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
          <h2 className="course-hero__title" dir="auto">
            {course.title}
          </h2>
          {course.description && (
            <p className="course-hero__description" dir="auto">
              {course.description}
            </p>
          )}
          {author?.name && <ExamAuthor author={author} isMine={course.isMine} />}
          <p className="course-card__meta">
            <span>{t(`community.courses.levels.${course.level}`)}</span>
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

          {isEnrolled && (
            <div className="course-progress">
              <span className="course-progress__track" aria-hidden="true">
                <span style={{ width: `${percent}%` }} />
              </span>
              <span className="course-progress__label">{t("community.courses.percent", { value: percent })}</span>
            </div>
          )}

          {actionError && (
            <p className="course-hero__description" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
              {actionError}
            </p>
          )}

          <div className="course-hero__actions">
            {isEnrolled ? (
              <span className="exam-button exam-button--ghost" aria-live="polite">
                <Icon name="check" size={16} strokeWidth={2.5} />
                {t("community.courses.enrolledBadge")}
              </span>
            ) : (
              <button type="button" className="exam-button" disabled={isEnrolling} onClick={handleEnroll}>
                <Icon name="graduation" size={16} />
                {t(isEnrolling ? "community.courses.enrolling" : "community.courses.enroll")}
              </button>
            )}
            {course.isMine && courses.isAuthoringSupported ? (
              <>
                <Link to={editCoursePath(course.id)} className="exam-button exam-button--ghost">
                  <Icon name="feather" size={16} />
                  {t("community.courses.edit")}
                </Link>
                <button type="button" className="exam-button exam-button--danger" onClick={remove}>
                  <Icon name="trash" size={16} />
                  {t("community.courses.delete")}
                </button>
              </>
            ) : (
              !course.isMine && <ReportButton targetType="course" targetId={course.id} title={course.title} />
            )}
          </div>
        </div>
      </section>

      {isEnrolled && percent === 100 && (
        <p className="course-done" role="status">
          🎉 {t("community.courses.finished")}
        </p>
      )}

      {detailError && course && (
        <p className="community-disclaimer" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
          {translateCourseMessage(t, detailError.formError)}
        </p>
      )}

      {isEnrolled ? (
        lesson ? (
          <div className="course-lesson">
            <LessonPlayer lesson={lesson} number={lessonIndex + 1} />
            <div className="course-lesson__actions">
              <button
                type="button"
                className={`exam-button ${isDone ? "exam-button--ghost" : ""}`}
                aria-pressed={isDone}
                disabled={isDone || isSavingProgress}
                onClick={finishLesson}
              >
                <Icon name="check" size={16} strokeWidth={2.5} />
                {isSavingProgress
                  ? t("community.courses.savingProgress")
                  : t(isDone ? "community.courses.lessonDoneStatus" : "community.courses.finishLesson")}
              </button>
              {nextLesson && (
                <Link to={coursePath(course.id, nextLesson.id)} replace className="exam-button exam-button--ghost">
                  {t("community.courses.nextLesson")}
                </Link>
              )}
            </div>
          </div>
        ) : (
          <p className="community-disclaimer">{t("community.courses.noLessons")}</p>
        )
      ) : (
        <p className="community-disclaimer">
          <Icon name="lock" size={16} />
          {t("community.courses.enrollToWatch")}
        </p>
      )}

      <section className="course-lessons">
        <h2 className="exam-section-title">{t("community.courses.lessons")}</h2>
        {lessons.length === 0 ? (
          <p className="community-disclaimer">{t("community.courses.noLessons")}</p>
        ) : (
          <ol>
            {lessons.map((item, index) => {
              const isItemDone = courses.isLessonDone(course.id, item.id);
              const content = (
                <>
                  <span className={`course-lessons__number ${isItemDone ? "is-done" : ""}`}>
                    {isItemDone ? <Icon name="check" size={14} strokeWidth={3} /> : index + 1}
                  </span>
                  <span className="course-lessons__title" dir="auto">
                    {item.title}
                  </span>
                  <span className="course-lessons__meta">
                    <Icon name={item.video ? "video" : "book"} size={14} />
                    {t("community.exams.minutes", { count: item.duration })}
                  </span>
                </>
              );

              return (
                <li key={item.id}>
                  {isEnrolled ? (
                    <Link
                      to={coursePath(course.id, item.id)}
                      replace
                      className={`course-lessons__item ${index === lessonIndex ? "is-current" : ""}`}
                      aria-current={index === lessonIndex ? "true" : undefined}
                    >
                      {content}
                    </Link>
                  ) : (
                    <div className="course-lessons__item is-locked">{content}</div>
                  )}
                </li>
              );
            })}
          </ol>
        )}
      </section>
    </>
  );
}

export default CourseView;
