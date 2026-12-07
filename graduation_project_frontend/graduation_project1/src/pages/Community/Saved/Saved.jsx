import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useOutletContext } from "react-router";
import { extractPostError, translatePostMessage } from "../../../api/postErrors.js";
import { getSavedPostsRequest } from "../../../api/posts.js";
import { useAuth } from "../../../hooks/useAuth.js";
import { mapPostResponse } from "../../../hooks/useStudyPosts.js";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import PostList, { TypeTabs } from "../PostList/PostList.jsx";
import { filterByType } from "../PostList/postFilters.js";

/**
 * المحفوظات: /community/saved
 * المنشورات والأسئلة التي حفظتها عبر GET /api/posts/saved
 */
function Saved() {
  const { t } = useTranslation();
  const { token, user } = useAuth();
  const { feed } = useOutletContext();
  const [tab, setTab] = useState("all");
  const [rawSaved, setRawSaved] = useState([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState(null);

  const loadSaved = useCallback(async () => {
    if (!token) {
      setRawSaved([]);
      setIsLoading(false);
      return;
    }

    setIsLoading(true);
    setError(null);
    try {
      const res = await getSavedPostsRequest({ page: 1, pageSize: 50 }, { token });
      setRawSaved(Array.isArray(res?.items) ? res.items : []);
    } catch (err) {
      setError(extractPostError(err));
    } finally {
      setIsLoading(false);
    }
  }, [token]);

  useEffect(() => {
    loadSaved();
  }, [loadSaved]);

  const savedIdSet = new Set(rawSaved.map((item) => item.postId));
  const savedPosts = rawSaved
    .map((item) => {
      const fromFeed = feed.posts.find((p) => p.id === item.postId);
      if (fromFeed) return fromFeed;
      return {
        ...mapPostResponse(item, {
          currentUserId: user?.id ?? null,
          savedPostIds: savedIdSet,
        }),
        isSaved: true,
      };
    })
    .filter((post) => post.isSaved);

  const saved = filterByType(savedPosts, tab);

  return (
    <>
      <StudyHeader title={t("community.nav.saved")}>
        <TypeTabs value={tab} onChange={setTab} />
      </StudyHeader>

      {isLoading && saved.length === 0 ? (
        <EmptyState icon="bookmark" title={t("studyApp.feed.loading")} />
      ) : error && saved.length === 0 ? (
        <EmptyState
          icon="bookmark"
          title={t("studyApp.feed.loadError")}
          text={translatePostMessage(t, error.formError)}
        >
          <button type="button" className="search-clear" onClick={loadSaved}>
            {t("studyApp.profile.retry")}
          </button>
        </EmptyState>
      ) : (
        <PostList
          posts={saved}
          actions={feed}
          empty={{ icon: "bookmark", title: t("community.saved.emptyTitle"), text: t("community.saved.emptyText") }}
        />
      )}
    </>
  );
}

export default Saved;
