import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useOutletContext, useParams } from "react-router";
import { ApiError } from "../../../api/client.js";
import { isGuid } from "../../../api/media.js";
import { extractPostError, translatePostMessage } from "../../../api/postErrors.js";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import CommunityPostCard from "../CommunityPostCard/CommunityPostCard.jsx";

/**
 * صفحة منشور أو سؤال: /community/post/:postId
 * يجلب المنشور وتفاصيله والتعليقات والاستطلاع من الخادم الفعلي.
 */
function CommunityPostDetail() {
  const { t } = useTranslation();
  const { postId } = useParams();
  const navigate = useNavigate();
  const { feed } = useOutletContext();
  const { loadPost } = feed;
  const [isLoading, setIsLoading] = useState(true);
  const [isNotFound, setIsNotFound] = useState(false);
  const [error, setError] = useState(null);

  const loadDetail = useCallback(async () => {
    if (!postId || !isGuid(postId)) {
      setIsLoading(false);
      setIsNotFound(true);
      return;
    }

    setIsLoading(true);
    setIsNotFound(false);
    setError(null);
    try {
      await loadPost(postId);
    } catch (err) {
      if (err instanceof ApiError && (err.status === 404 || err.status === 400)) {
        setIsNotFound(true);
      } else {
        setError(extractPostError(err));
      }
    } finally {
      setIsLoading(false);
    }
  }, [loadPost, postId]);

  useEffect(() => {
    loadDetail();
  }, [loadDetail]);

  const post = feed.posts.find((item) => item.id === postId);
  const isQuestion = post?.type === "question";

  // بعد حذف المنشور نرجع للرئيسية
  async function handleDelete(id) {
    await feed.deletePost(id);
    navigate("/community");
  }

  return (
    <>
      <StudyHeader title={t(isQuestion ? "community.types.question" : "community.types.post")} backTo="/community" />

      {isLoading && !post ? (
        <EmptyState icon="comment" title={t("studyApp.feed.loading")} />
      ) : error && !post ? (
        <EmptyState
          icon="comment"
          title={t("studyApp.feed.loadError")}
          text={translatePostMessage(t, error.formError)}
        >
          <button type="button" className="search-clear" onClick={loadDetail}>
            {t("studyApp.profile.retry")}
          </button>
        </EmptyState>
      ) : post && !isNotFound ? (
        <>
          {isQuestion && (
            <p className="community-disclaimer">
              <CommunityIcon name="badge" size={16} />
              {t("community.disclaimer")}
            </p>
          )}
          <CommunityPostCard key={post.id} post={post} isDetail actions={{ ...feed, deletePost: handleDelete }} />
        </>
      ) : (
        <EmptyState icon="comment" title={t("studyApp.detail.notFound")} text={t("studyApp.detail.notFoundText")} />
      )}
    </>
  );
}

export default CommunityPostDetail;
