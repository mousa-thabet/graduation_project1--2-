import { useState } from "react";
import { Trans, useTranslation } from "react-i18next";
import { Link, useOutletContext } from "react-router";
import Icon from "../../components/Icon/Icon.jsx";
import StudyHeader from "../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../Study/EmptyState/EmptyState.jsx";
import { extractNotificationError, translateNotificationMessage } from "../../api/notificationErrors.js";
import { formatTimeAgo } from "../../utils/format.js";
import "./Notifications.css";

// التبويبات المدعومة من الخادم: الكل، التواصل، وادرس معي
const TABS = ["all", "social", "study"];

const tabLabel = (tab) =>
  tab === "social" ? "studyApp.sections.social" : `studyApp.notifications.tabs.${tab}`;

// أيقونة كل نوع إشعار (تشمل أنواع AreaTk Backend الفعلية)
const TYPE_ICONS = {
  PostLike: "heart",
  CommentLike: "heart",
  PostComment: "comment",
  CommentReply: "comment",
  PollVote: "checkSquare",
  like: "heart",
  follow: "users",
  mention: "atSign",
  live: "radio",
  plan: "calendar",
  soundApproved: "music",
  soundRejected: "music",
  sceneApproved: "image",
  sceneRejected: "image",
  badgeApproved: "shield",
  badgeRejected: "shield",
  branchApproved: "plus",
  branchRejected: "plus",
  communityLive: "radio",
  newExam: "checkSquare",
  newCourse: "graduation",
  reportReviewed: "flag",
};

function getTypeStyleClass(type) {
  if (type === "PostLike" || type === "CommentLike" || type === "like") return "like";
  if (type === "live" || type === "communityLive") return "live";
  if (type === "follow") return "follow";
  return String(type ?? "general");
}

function getLink(notification) {
  if (notification.link) return notification.link;
  if (notification.studyRoomId) return `/study/streams/live/${notification.studyRoomId}`;
  if (notification.postId) {
    const prefix = notification.section === "study" ? "/study/post/" : "/community/post/";
    return `${prefix}${notification.postId}`;
  }

  switch (notification.type) {
    case "follow":
      return `/study/search?q=${encodeURIComponent(`@${notification.actor?.handle ?? ""}`)}`;
    case "soundApproved":
    case "soundRejected":
      return "/study/library?tab=sounds";
    case "sceneApproved":
    case "sceneRejected":
      return "/study/library?tab=scenes";
    case "badgeApproved":
    case "badgeRejected":
      return "/community/badges";
    default:
      return "/study";
  }
}

/**
 * إشعار واحد: أيقونة النوع، صاحب الإشعار، النص، وجزء من المنشور إن وجد.
 */
function NotificationItem({ notification, postText, onOpen }) {
  const { i18n } = useTranslation();
  const { type, actor, isRead } = notification;
  const styleType = getTypeStyleClass(type);

  return (
    <li>
      <Link
        to={getLink(notification)}
        className={`notification notification--${styleType} ${isRead ? "" : "is-unread"}`}
        onClick={() => {
          if (!isRead) onOpen(notification.id);
        }}
      >
        <span className="notification__icon">
          <Icon name={TYPE_ICONS[type] ?? "bell"} size={22} />
        </span>

        <span className="notification__body">
          {actor?.name && (
            <span className="notification__avatar" aria-hidden="true">
              {actor.name.charAt(0)}
            </span>
          )}

          <span className="notification__text">
            <Trans
              i18nKey={notification.i18nKey ?? `studyApp.notifications.types.${type}`}
              values={{
                name: actor?.name || "",
                title: notification.title ?? "",
                task: notification.task ?? "",
              }}
              components={{ b: <strong dir="auto" />, t: <bdi /> }}
            />
          </span>

          {postText && <span className="notification__post">{postText}</span>}

          <span className="notification__time">
            {formatTimeAgo(notification.createdAt, i18n.resolvedLanguage)}
          </span>
        </span>

        {!isRead && <span className="notification__dot" aria-hidden="true" />}
      </Link>
    </li>
  );
}

/**
 * صفحة الإشعارات الفعلية: /notifications و /community/notifications
 */
function Notifications() {
  const { t } = useTranslation();
  const { notifications, feed } = useOutletContext();
  const [isMarkingAll, setIsMarkingAll] = useState(false);
  const [actionError, setActionError] = useState("");

  const tab = TABS.includes(notifications.sectionFilter) ? notifications.sectionFilter : "all";
  const unreadOnly = Boolean(notifications.unreadOnly);

  const visible = notifications.notifications.filter((notification) => {
    if (tab !== "all" && notification.section !== tab) return false;
    if (unreadOnly && notification.isRead) return false;
    return true;
  });

  function getPostText(postId) {
    return postId ? feed?.posts?.find((post) => post.id === postId)?.text : null;
  }

  function handleTabChange(nextTab) {
    setActionError("");
    notifications.setFilters({ section: nextTab, unreadOnly }).catch((err) => {
      setActionError(translateNotificationMessage(t, extractNotificationError(err).formError));
    });
  }

  function handleUnreadToggle() {
    setActionError("");
    notifications.setFilters({ section: tab, unreadOnly: !unreadOnly }).catch((err) => {
      setActionError(translateNotificationMessage(t, extractNotificationError(err).formError));
    });
  }

  async function handleMarkAllRead() {
    if (isMarkingAll) return;
    setIsMarkingAll(true);
    setActionError("");
    try {
      await notifications.markAllRead(tab === "all" ? undefined : tab);
    } catch (err) {
      setActionError(translateNotificationMessage(t, extractNotificationError(err).formError));
    } finally {
      setIsMarkingAll(false);
    }
  }

  function handleOpenNotification(id) {
    Promise.resolve(notifications.markRead(id)).catch((err) => {
      setActionError(translateNotificationMessage(t, extractNotificationError(err).formError));
    });
  }

  const showControls =
    notifications.unreadCount > 0 || visible.length > 0 || unreadOnly;

  return (
    <>
      <StudyHeader title={t("studyApp.nav.notifications")}>
        <div className="study-tabs" role="tablist">
          {TABS.map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={tab === item}
              className="study-tabs__tab"
              onClick={() => handleTabChange(item)}
            >
              {t(tabLabel(item))}
            </button>
          ))}
        </div>
      </StudyHeader>

      {showControls && (
        <div className="notifications-bar">
          <span>
            {notifications.unreadCount > 0
              ? t("studyApp.nav.unread", { count: notifications.unreadCount })
              : t("studyApp.nav.notifications")}
          </span>
          <div style={{ display: "flex", gap: "8px", flexWrap: "wrap", alignItems: "center" }}>
            <button
              type="button"
              aria-pressed={unreadOnly}
              onClick={handleUnreadToggle}
            >
              {t("studyApp.notifications.unreadOnly")}
            </button>
            {notifications.unreadCount > 0 && (
              <button type="button" disabled={isMarkingAll} onClick={handleMarkAllRead}>
                <Icon name="check" size={16} strokeWidth={2.5} />
                {t("studyApp.notifications.markAll")}
              </button>
            )}
          </div>
        </div>
      )}

      {actionError && (
        <p role="alert" style={{ padding: "8px 20px", color: "var(--color-danger, #dc2626)", fontSize: "14px" }}>
          {actionError}
        </p>
      )}

      {notifications.isLoading && visible.length === 0 ? (
        <EmptyState icon="bell" title={t("studyApp.notifications.loading")} />
      ) : notifications.error && visible.length === 0 ? (
        <EmptyState
          icon="bell"
          title={t("studyApp.notifications.serverErrors.requestFailed")}
          text={translateNotificationMessage(t, notifications.error.formError)}
        >
          <button
            type="button"
            className="search-clear"
            onClick={() => {
              notifications.reload().catch(() => {});
            }}
          >
            {t("studyApp.notifications.retry")}
          </button>
        </EmptyState>
      ) : visible.length > 0 ? (
        <>
          <ul className="notifications">
            {visible.map((notification) => (
              <NotificationItem
                key={notification.id}
                notification={notification}
                postText={getPostText(notification.postId)}
                onOpen={handleOpenNotification}
              />
            ))}
          </ul>

          {notifications.hasNextPage && (
            <div style={{ padding: "16px 20px", textAlign: "center" }}>
              <button
                type="button"
                className="search-clear"
                disabled={notifications.isLoadingMore}
                onClick={() => {
                  notifications.loadMore().catch((err) => {
                    setActionError(translateNotificationMessage(t, extractNotificationError(err).formError));
                  });
                }}
              >
                {notifications.isLoadingMore
                  ? t("studyApp.notifications.loading")
                  : t("studyApp.notifications.loadMore")}
              </button>
            </div>
          )}
        </>
      ) : (
        <EmptyState
          icon="bell"
          title={t("studyApp.notifications.empty")}
          text={t("studyApp.notifications.emptyText")}
        />
      )}
    </>
  );
}

export default Notifications;
