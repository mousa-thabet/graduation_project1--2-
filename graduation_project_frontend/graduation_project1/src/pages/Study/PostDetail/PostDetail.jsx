import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useOutletContext, useParams } from "react-router";
import { ApiError } from "../../../api/client.js";
import { isGuid } from "../../../api/media.js";
import { extractPostError, translatePostMessage } from "../../../api/postErrors.js";
import StudyHeader from "../StudyHeader/StudyHeader.jsx";
import EmptyState from "../EmptyState/EmptyState.jsx";
import PostCard from "../Posts/PostCard/PostCard.jsx";

/**
 * صفحة منشور واحد: /study/post/:postId
 * يجلب المنشور وتفاصيله والتعليقات والاستطلاع من الخادم الفعلي.
 */
function PostDetail() {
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

  // بعد حذف المنشور نرجع للمنشورات
  async function handleDelete(id) {
    await feed.deletePost(id);
    navigate("/study");
  }

  // الضغط على وسم يفتح نتائج البحث عنه
  function handleTagClick(tag) {
    navigate(`/study/search?q=${encodeURIComponent(`#${tag}`)}`);
  }

  return (
    <>
      <StudyHeader title={t("studyApp.detail.title")} backTo="/study" />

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
        <PostCard
          key={post.id}
          post={post}
          isDetail
          actions={{ ...feed, deletePost: handleDelete }}
          onTagClick={handleTagClick}
        />
      ) : (
        <EmptyState icon="comment" title={t("studyApp.detail.notFound")} text={t("studyApp.detail.notFoundText")} />
      )}
    </>
  );
}

export default PostDetail;
