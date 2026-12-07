import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { extractPostError, translatePostMessage } from "../../../../../api/postErrors.js";
import Icon from "../../../../../components/Icon/Icon.jsx";
import Avatar from "../../../../../components/Avatar/Avatar.jsx";
import { UserBadges } from "../../../../../components/UserBadge/UserBadge.jsx";
import { useProfilePath } from "../../../../../hooks/useProfilePath.js";
import { REPORT_LIMIT } from "../../../../../data/studyPosts.js";
import { formatCount, formatTimeAgo } from "../../../../../utils/format.js";
import "./Comments.css";

/**
 * تعليق واحد: الكاتب (رابط لحسابه) وشاراته، النص، والأزرار (إعجاب، رد، تعديل، حذف).
 */
function Comment({ comment, isReply, onLike, onReply, onReport, onEdit, onDelete }) {
  const { t, i18n } = useTranslation();
  // رابط حساب الكاتب داخل القسم المفتوح (ادرس معي أو التواصل)
  const profilePath = useProfilePath();
  const language = i18n.resolvedLanguage;
  const [showAnyway, setShowAnyway] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [editText, setEditText] = useState(comment.text);
  const [isSavingEdit, setIsSavingEdit] = useState(false);
  const [actionError, setActionError] = useState("");

  // التعليق المخفي بسبب البلاغات
  if (comment.reports >= REPORT_LIMIT && !showAnyway) {
    return (
      <div className={`comment-hidden ${isReply ? "is-reply" : ""}`}>
        <Icon name="flag" size={14} />
        <span>{t("studyApp.comments.hidden")}</span>
        <button type="button" onClick={() => setShowAnyway(true)}>
          {t("studyApp.post.showAnyway")}
        </button>
      </div>
    );
  }

  const authorRouteId = comment.isMine
    ? comment.author.handle
    : comment.author.id || comment.author.handle;

  async function handleSaveEdit(event) {
    event.preventDefault();
    const trimmed = editText.trim();
    if (!trimmed || trimmed === comment.text || isSavingEdit) return;

    setIsSavingEdit(true);
    setActionError("");
    try {
      await onEdit?.(comment.id, trimmed);
      setIsEditing(false);
    } catch (err) {
      setActionError(extractPostError(err).formError);
    } finally {
      setIsSavingEdit(false);
    }
  }

  return (
    <div className={`comment ${isReply ? "is-reply" : ""}`}>
      <Link to={profilePath(authorRouteId)} className="comment__avatar" tabIndex={-1} aria-hidden="true">
        <Avatar person={comment.author} />
      </Link>

      <div className="comment__main">
        <div className="comment__body">
          <span className="comment__head">
            <Link to={profilePath(authorRouteId)} className="comment__name">
              <strong dir="auto">{comment.author.name}</strong>
            </Link>{" "}
            <UserBadges badges={comment.author.badges} size={14} handle={comment.author.handle} />{" "}
            · {formatTimeAgo(comment.createdAt, language)}
            {comment.editedAt && ` · ${t("studyApp.post.edited")}`}
          </span>
          {/* اسم الشخص الذي نرد عليه */}
          {comment.replyTo && (
            <span className="comment__reply-to">
              {t("studyApp.comments.replyTo")}{" "}
              <Link to={profilePath(comment.replyTo)} className="comment__mention">
                <bdi>@{comment.replyTo}</bdi>
              </Link>
            </span>
          )}
          {isEditing ? (
            <form className="post__edit" onSubmit={handleSaveEdit}>
              <input
                type="text"
                value={editText}
                maxLength={200}
                autoFocus
                onChange={(event) => {
                  setEditText(event.target.value);
                  setActionError("");
                }}
              />
              <div className="post__edit-bar">
                <button
                  type="button"
                  className="post__edit-cancel"
                  disabled={isSavingEdit}
                  onClick={() => {
                    setEditText(comment.text);
                    setIsEditing(false);
                    setActionError("");
                  }}
                >
                  {t("studyApp.comments.cancel")}
                </button>
                <button
                  type="submit"
                  className="post__edit-save"
                  disabled={isSavingEdit || !editText.trim() || editText.trim() === comment.text}
                >
                  {t("studyApp.comments.save")}
                </button>
              </div>
            </form>
          ) : (
            <p>{comment.text}</p>
          )}
          {actionError && (
            <p className="comments__status" role="alert">
              {translatePostMessage(t, actionError)}
            </p>
          )}
        </div>

        <div className="comment__actions">
          <button
            type="button"
            className={`comment__action comment__action--like ${comment.isLiked ? "is-liked" : ""}`}
            aria-pressed={comment.isLiked}
            aria-label={t("studyApp.post.like")}
            onClick={() => onLike(comment.id)}
          >
            <Icon name="heart" size={14} />
            {comment.likes > 0 && <span key={comment.likes}>{formatCount(comment.likes, language)}</span>}
          </button>

          <button type="button" className="comment__action" onClick={() => onReply(comment)}>
            {t("studyApp.comments.reply")}
          </button>

          {comment.isMine ? (
            <>
              {onEdit && (
                <button
                  type="button"
                  className="comment__action"
                  onClick={() => {
                    setEditText(comment.text);
                    setIsEditing((v) => !v);
                    setActionError("");
                  }}
                >
                  {t("studyApp.comments.edit")}
                </button>
              )}
              <button type="button" className="comment__action is-danger" onClick={() => onDelete(comment.id)}>
                {t("studyApp.comments.delete")}
              </button>
            </>
          ) : (
            onReport && (
              <button
                type="button"
                className="comment__action"
                disabled={comment.isReported}
                onClick={() => onReport(comment.id)}
              >
                {comment.isReported ? t("studyApp.comments.reported") : t("studyApp.comments.report")}
              </button>
            )
          )}
        </div>
      </div>
    </div>
  );
}

/**
 * قائمة التعليقات مع الردود (مستوى واحد تحت كل تعليق) ونموذج الكتابة.
 * onSubmit(text, reply): reply = { parentId, handle } عند الرد
 */
function Comments({
  comments,
  isLoadingComments = false,
  commentError = null,
  onRetryComments,
  onSubmit,
  onLike,
  onReport,
  onEdit,
  onDelete,
}) {
  const { t } = useTranslation();
  const [text, setText] = useState("");
  const [replyTarget, setReplyTarget] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState("");
  const inputRef = useRef(null);

  const topLevel = comments.filter((comment) => !comment.parentId);
  const repliesOf = (id) => comments.filter((comment) => comment.parentId === id);

  // الرد على رد يبقى تحت التعليق الأصلي نفسه
  function handleReply(comment) {
    setReplyTarget({ parentId: comment.parentId ?? comment.id, handle: comment.author.handle });
    inputRef.current.focus();
  }

  async function handleSubmit(event) {
    event.preventDefault();
    if (text.trim() === "" || isSubmitting) return;

    setIsSubmitting(true);
    setSubmitError("");
    try {
      await onSubmit(text.trim(), replyTarget);
      setText("");
      setReplyTarget(null);
    } catch (err) {
      setSubmitError(extractPostError(err).formError);
    } finally {
      setIsSubmitting(false);
    }
  }

  const commentProps = { onLike, onReply: handleReply, onReport, onEdit, onDelete };

  return (
    <div className="comments">
      {isLoadingComments && topLevel.length === 0 && (
        <p className="comments__status" role="status">
          {t("studyApp.comments.loading")}
        </p>
      )}

      {commentError && (
        <div className="comments__error" role="alert">
          <span>{translatePostMessage(t, commentError.formError)}</span>
          {onRetryComments && (
            <button type="button" className="comments__retry" onClick={onRetryComments}>
              {t("studyApp.profile.retry")}
            </button>
          )}
        </div>
      )}

      {topLevel.map((comment) => (
        <div key={comment.id} className="comments__thread">
          <Comment comment={comment} {...commentProps} />
          {repliesOf(comment.id).map((reply) => (
            <Comment key={reply.id} comment={reply} isReply {...commentProps} />
          ))}
        </div>
      ))}

      {/* شريط "ترد على @..." */}
      {replyTarget && (
        <div className="comments__replying">
          <span>
            {t("studyApp.comments.replyingTo")}{" "}
            <bdi>@{replyTarget.handle}</bdi>
          </span>
          <button type="button" aria-label={t("studyApp.comments.cancelReply")} onClick={() => setReplyTarget(null)}>
            <Icon name="x" size={14} strokeWidth={2.5} />
          </button>
        </div>
      )}

      {submitError && (
        <p className="comments__error" role="alert">
          {translatePostMessage(t, submitError)}
        </p>
      )}

      <form className="comments__form" onSubmit={handleSubmit}>
        <input
          ref={inputRef}
          type="text"
          value={text}
          maxLength={200}
          placeholder={t(replyTarget ? "studyApp.comments.replyPlaceholder" : "studyApp.post.commentPlaceholder")}
          aria-label={t("studyApp.post.commentPlaceholder")}
          onChange={(event) => {
            setText(event.target.value);
            setSubmitError("");
          }}
        />
        <button type="submit" aria-label={t("studyApp.post.send")} disabled={text.trim() === "" || isSubmitting}>
          <Icon name="send" size={18} />
        </button>
      </form>
    </div>
  );
}

export default Comments;
