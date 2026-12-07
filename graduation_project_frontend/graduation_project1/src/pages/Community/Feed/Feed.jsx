import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  useLocation,
  useNavigate,
  useOutletContext,
} from "react-router";

import { translatePostMessage } from "../../../api/postErrors.js";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import CommunityComposer from "../CommunityComposer/CommunityComposer.jsx";
import PostList, {
  TypeTabs,
} from "../PostList/PostList.jsx";

import { filterByType } from "../PostList/postFilters.js";

const TAB_TO_TYPE = {
  all: null,
  posts: "Post",
  questions: "Question",
  videos: "Video",
  live: "Live",
};

function Feed() {
  const { t } = useTranslation();
  const { feed, memberships, me } = useOutletContext();

  const location = useLocation();
  const navigate = useNavigate();

  const [tab, setTab] = useState("all");
  const [draft, setDraft] = useState(
    location.state?.draft ?? null
  );

  const composerRef = useRef(null);

  const { setQuery } = feed;

  useEffect(() => {
    setQuery?.({
      mode: "all",
      type: TAB_TO_TYPE[tab] ?? null,
      tag: null,
      communityId: null,
      branchId: null,
    });
  }, [tab, setQuery]);

  useEffect(() => {
    if (!location.state?.compose) return;

    const textarea = composerRef.current;

    textarea?.focus();
    textarea?.setSelectionRange(
      textarea.value.length,
      textarea.value.length
    );

    window.scrollTo({
      top: 0,
      behavior: "smooth",
    });

    navigate(".", {
      replace: true,
      state: null,
    });
  }, [location.state, navigate]);

  const visiblePosts = filterByType(feed.posts, tab);

  return (
    <>
      <StudyHeader title={t("community.nav.home")}>
        <TypeTabs
          value={tab}
          onChange={setTab}
        />
      </StudyHeader>

      <CommunityComposer
        key={draft?.id ?? "new"}
        feed={feed}
        me={me}
        composerRef={composerRef}
        myCommunities={memberships.myCommunities}
        draft={draft}
        onDraftDone={() => setDraft(null)}
      />

      {feed.isLoading && visiblePosts.length === 0 ? (
        <EmptyState icon="home" title={t("studyApp.feed.loading")} />
      ) : feed.error && visiblePosts.length === 0 ? (
        <EmptyState
          icon="home"
          title={t("studyApp.feed.loadError")}
          text={translatePostMessage(t, feed.error.formError)}
        >
          <button type="button" className="search-clear" onClick={feed.reload}>
            {t("studyApp.profile.retry")}
          </button>
        </EmptyState>
      ) : (
        <>
          <PostList
            posts={visiblePosts}
            actions={feed}
            empty={{
              icon: "home",
              title: t("community.feed.emptyTitle"),
              text: t("community.feed.emptyText"),
            }}
          />

          {feed.hasNextPage && (
            <button
              type="button"
              className="search-clear"
              disabled={feed.isLoadingMore}
              onClick={feed.loadMore}
            >
              {feed.isLoadingMore ? t("studyApp.feed.loadingMore") : t("studyApp.feed.loadMore")}
            </button>
          )}
        </>
      )}
    </>
  );
}

export default Feed;