import { useEffect, useState } from "react";
import { createPortal } from "react-dom";
import { useTranslation } from "react-i18next";
import {
  Link,
  useNavigate,
  useOutletContext,
  useParams,
} from "react-router";

import { isGuid } from "../../../api/media.js";
import { translatePostMessage } from "../../../api/postErrors.js";
import { translateCommunityMessage } from "../../../api/communityErrors.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { useCommunityMembers } from "../../../hooks/useMemberships.js";

import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import Icon from "../../../components/Icon/Icon.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import JoinButton from "../JoinButton/JoinButton.jsx";

import BranchPicker, {
  CommunityJoinButton,
} from "../BranchPicker/BranchPicker.jsx";

import CommunityComposer from "../CommunityComposer/CommunityComposer.jsx";
import PostList, { TypeTabs } from "../PostList/PostList.jsx";
import { filterByType } from "../PostList/postFilters.js";

import {
  GENERAL_ID,
  communityPath,
  findBranch,
  findCommunity,
  localName,
} from "../../../data/communities.js";

import { formatCount, formatTimeAgo } from "../../../utils/format.js";

import "../../Study/Search/Search.css";
import "./CommunityPage.css";

const TAB_TO_TYPE = { all: null, posts: "Post", questions: "Question", videos: "Video", live: "Live" };

function CommunityMembersDialog({ community, branch, membersHook, onClose }) {
  const { t, i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const title = localName(branch ?? community, language);

  useEffect(() => {
    function onKeyDown(event) {
      if (event.key === "Escape") onClose();
    }
    const overflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    document.addEventListener("keydown", onKeyDown);
    return () => {
      document.body.style.overflow = overflow;
      document.removeEventListener("keydown", onKeyDown);
    };
  }, [onClose]);

  return createPortal(
    <div className="branch-picker" onClick={onClose}>
      <div
        className="branch-picker__box"
        role="dialog"
        aria-modal="true"
        aria-labelledby="community-members-title"
        style={{ "--track": community.color }}
        onClick={(event) => event.stopPropagation()}
      >
        <header className="branch-picker__head">
          <span className="branch-picker__icon" aria-hidden="true">
            <CommunityIcon name={branch ? "branch" : community.icon ?? community.id} size={22} />
          </span>
          <div>
            <h2 id="community-members-title">
              {t("community.members.title")} — {title}
            </h2>
            <p>
              {t("community.membersCount", {
                value: formatCount(membersHook.totalCount || (branch?.memberCount ?? community.memberCount ?? 0), language),
              })}
            </p>
          </div>
          <button
            type="button"
            className="branch-picker__close"
            aria-label={t("community.members.close")}
            onClick={onClose}
          >
            <Icon name="x" size={18} />
          </button>
        </header>

        <div className="branch-picker__body">
          {membersHook.isLoading && membersHook.members.length === 0 ? (
            <p className="branch-list__empty">{t("community.members.loading")}</p>
          ) : membersHook.error && membersHook.members.length === 0 ? (
            <div className="branch-list__empty" role="alert">
              <p>{translateCommunityMessage(t, membersHook.error.formError)}</p>
              <button type="button" className="branch-picker__button" onClick={membersHook.reload}>
                {t("community.server.retry")}
              </button>
            </div>
          ) : membersHook.members.length === 0 ? (
            <p className="branch-list__empty">{t("community.members.empty")}</p>
          ) : (
            <ul className="branch-list__items">
              {membersHook.members.map((member) => (
                <li key={member.userId} className="branch-option">
                  <div className="branch-option__label" style={{ cursor: "default" }}>
                    <span className="branch-option__text">
                      <strong dir="auto">{member.displayName}</strong>
                      <small dir="ltr">
                        @{member.userName} · {formatTimeAgo(member.joinedAtUtc, language)}
                      </small>
                    </span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>

        <footer className="branch-picker__footer">
          {membersHook.hasNextPage && (
            <button
              type="button"
              className="branch-picker__button"
              disabled={membersHook.isLoading}
              onClick={membersHook.loadMore}
            >
              {membersHook.isLoading ? t("community.members.loading") : t("community.members.loadMore")}
            </button>
          )}
          <button type="button" className="branch-picker__button branch-picker__button--primary" onClick={onClose}>
            {t("community.members.close")}
          </button>
        </footer>
      </div>
    </div>,
    document.body,
  );
}

function CommunityPage() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();

  const { communityId, branchId } = useParams();
  const { feed, memberships, me, badges } = useOutletContext();

  const [tab, setTab] = useState("all");
  const [isPicking, setIsPicking] = useState(false);
  const [isMembersOpen, setIsMembersOpen] = useState(false);
  const [detailLoading, setDetailLoading] = useState(false);

  const language = i18n.resolvedLanguage;
  const isArabic = language === "ar";
  const serverCommunities = useServerCommunities();

  const isServerCommunityId = isGuid(communityId);
  const serverCommunity = isServerCommunityId
    ? serverCommunities.communities.find((item) => item.id === communityId)
    : null;
  const serverBranches = isServerCommunityId ? serverCommunities.branchesByCommunity[communityId] : undefined;
  const resolvedBranches = Array.isArray(serverBranches) ? serverBranches : serverCommunity?.branches ?? [];
  const serverBranch =
    branchId && isGuid(branchId) ? resolvedBranches.find((item) => item.id === branchId) : null;

  const { getCommunityDetail } = serverCommunities;
  useEffect(() => {
    if (!isServerCommunityId) return;
    let active = true;
    setDetailLoading(true);
    getCommunityDetail(communityId)
      .catch(() => {})
      .finally(() => {
        if (active) setDetailLoading(false);
      });
    return () => {
      active = false;
    };
  }, [communityId, isServerCommunityId, getCommunityDetail]);

  const membersHook = useCommunityMembers({
    communityId: isServerCommunityId ? communityId : null,
    branchId: branchId && isGuid(branchId) ? branchId : null,
    pageSize: 20,
    enabled: isMembersOpen,
  });

  const { setQuery } = feed;
  useEffect(() => {
    if (!isServerCommunityId) return;
    setQuery?.({
      mode: branchId && isGuid(branchId) ? "branch" : "community",
      communityId,
      branchId: branchId && isGuid(branchId) ? branchId : null,
      type: TAB_TO_TYPE[tab] ?? null,
      tag: null,
    });
  }, [isServerCommunityId, communityId, branchId, tab, setQuery]);

  const staticCommunity = !isServerCommunityId ? findCommunity(communityId) : null;
  const staticBranch = !isServerCommunityId ? findBranch(communityId, branchId) : null;
  const community = serverCommunity
    ? {
        ...serverCommunity,
        branches: resolvedBranches,
      }
    : staticCommunity;
  const branch = serverBranch ?? staticBranch;

  const isWaitingServerCommunity =
    isServerCommunityId &&
    (serverCommunities.isLoading || detailLoading || (Boolean(branchId) && !Array.isArray(serverBranches)));

  if (!isWaitingServerCommunity && (!community || (branchId && !branch))) {
    return (
      <>
        <StudyHeader
          title={t("community.page.notFound")}
          backTo="/community/explore"
        />

        <EmptyState
          icon="search"
          title={t("community.page.notFound")}
          text={t("community.page.notFoundText")}
        >
          <Link to="/community/explore" className="search-clear">
            {t("community.nav.explore")}
          </Link>
        </EmptyState>
      </>
    );
  }

  if (!community) {
    return (
      <>
        <StudyHeader title={t("community.nav.explore")} backTo="/community/explore" />
        <EmptyState icon="search" title={t("studyApp.feed.loading")} />
      </>
    );
  }

  const isGeneral = Boolean(community.isGeneral) || community.id === GENERAL_ID;
  const communityName = localName(community, language);

  const title = branch
    ? localName(branch, language)
    : communityName;

  const isJoined = branch
    ? memberships.isBranchJoined(community.id, branch.id)
    : memberships.isJoined(community.id);

  // خيارات الفلتر: الفروع المنضم لها فقط.
  const joinedBranches = community.branches.filter((item) =>
    memberships.isBranchJoined(community.id, item.id)
  );

  // عند فتح رابط فرع غير منضم له، يظهر اسمه الحالي بخيار معطّل.
  const isOutsideJoinedBranches =
    branch &&
    !joinedBranches.some((item) => item.id === branch.id);

  const placePosts = isServerCommunityId
    ? feed.posts
    : feed.posts.filter((post) => {
        if (branch) {
          return post.communityId === community.id && post.branchId === branch.id;
        }

        return isGeneral || post.communityId === community.id;
      });

  const visiblePosts = filterByType(placePosts, tab);

  return (
    <>
      <StudyHeader
        title={title}
        backTo={
          branch
            ? communityPath(community.id)
            : "/community/explore"
        }
      >
        <TypeTabs value={tab} onChange={setTab} />
      </StudyHeader>

      <section
        className="community-hero"
        style={{ "--track": community.color }}
      >
        <div className="community-hero__cover" aria-hidden="true">
          <CommunityIcon
            name={community.icon ?? community.id}
            size={140}
            strokeWidth={1.2}
          />
        </div>

        <div className="community-hero__body">
          <span className="community-hero__icon">
            <CommunityIcon name={community.icon ?? community.id} size={30} />
          </span>

          <div className="community-hero__text">
            {branch && (
              <Link
                to={communityPath(community.id)}
                className="community-hero__parent"
              >
                {communityName}
              </Link>
            )}

            <h2 className="community-hero__title">{title}</h2>

            {!branch && (
              <p className="community-hero__description">
                {community.description[language] ??
                  community.description.en}
              </p>
            )}

            <p className="community-hero__stats">
              {isServerCommunityId ? (
                <>
                  <button
                    type="button"
                    className="community-content-filter__suggest"
                    style={{ minHeight: "28px", padding: "2px 10px", fontSize: "12px" }}
                    onClick={() => setIsMembersOpen(true)}
                  >
                    {t("community.membersCount", {
                      value: formatCount(
                        branch ? branch.memberCount ?? 0 : community.memberCount ?? community.members ?? 0,
                        language,
                      ),
                    })}
                  </button>
                  <span aria-hidden="true">·</span>
                </>
              ) : (
                !branch && (
                  <>
                    {t("community.membersCount", {
                      value: formatCount(community.members, language),
                    })}

                    <span aria-hidden="true">·</span>
                  </>
                )
              )}

              {t("community.postsCount", {
                value: placePosts.length,
              })}
            </p>
          </div>

          {branch ? (
            <JoinButton
              isJoined={isJoined}
              disabled={memberships.isMutating(branch.id)}
              label={t(
                isJoined
                  ? "community.join.leaveNamed"
                  : "community.join.joinNamed",
                { name: title }
              )}
              onToggle={() => {
                Promise.resolve(memberships.toggleBranch(community.id, branch.id)).catch(() => {});
              }}
            />
          ) : (
            <CommunityJoinButton
              community={community}
              onPick={() => setIsPicking(true)}
            />
          )}
        </div>

        {memberships.actionError && (
          <p
            className="community-disclaimer"
            role="alert"
            style={{ color: "var(--color-danger, #dc2626)" }}
          >
            {translateCommunityMessage(t, memberships.actionError.formError)}
          </p>
        )}

        {community.branches.length > 0 && (
          <div className="community-content-filter">
            <label className="community-content-filter__field">
              <span>
                {isArabic
                  ? "تصفية حسب الفرع"
                  : "Filter by branch"}
              </span>

              <select
                value={branch?.id ?? ""}
                onChange={(event) =>
                  navigate(
                    communityPath(
                      community.id,
                      event.target.value
                    )
                  )
                }
              >
                <option value="">
                  {isArabic
                    ? "العام (كل المحتوى)"
                    : "General (all content)"}
                </option>

                {isOutsideJoinedBranches && (
                  <option value={branch.id} disabled>
                    {localName(branch, language)}
                  </option>
                )}

                {joinedBranches.map((item) => (
                  <option key={item.id} value={item.id}>
                    {localName(item, language)}
                  </option>
                ))}
              </select>
            </label>

            {badges.hasBadge && (
              <Link
                to={`/community/branch-requests?community=${community.id}`}
                className="community-content-filter__suggest"
              >
                <Icon
                  name="plus"
                  size={14}
                  strokeWidth={2.5}
                />

                {t("community.branchRequests.suggest")}
              </Link>
            )}
          </div>
        )}
      </section>

      {isPicking && (
        <BranchPicker
          community={community}
          onClose={() => setIsPicking(false)}
        />
      )}

      {isMembersOpen && isServerCommunityId && (
        <CommunityMembersDialog
          community={community}
          branch={branch}
          membersHook={membersHook}
          onClose={() => setIsMembersOpen(false)}
        />
      )}

      {memberships.isJoined(community.id) ? (
        <CommunityComposer
          key={`${community.id}/${branch?.id ?? ""}`}
          feed={feed}
          me={me}
          myCommunities={memberships.myCommunities}
          defaultCommunityId={community.id}
          defaultBranchId={branch?.id ?? ""}
        />
      ) : (
        <p className="community-disclaimer">
          <Icon name="lock" size={16} />

          {t("community.page.joinToPost", {
            name: communityName,
          })}
        </p>
      )}

      {feed.isLoading && visiblePosts.length === 0 ? (
        <EmptyState icon="comment" title={t("studyApp.feed.loading")} />
      ) : feed.error && visiblePosts.length === 0 ? (
        <EmptyState
          icon="comment"
          title={t("studyApp.feed.loadError")}
          text={translatePostMessage(t, feed.error.formError)}
        >
          <button type="button" className="search-clear" onClick={feed.reload}>
            {t("studyApp.profile.retry")}
          </button>
        </EmptyState>
      ) : (
        <PostList
          posts={visiblePosts}
          actions={feed}
          empty={{
            icon: "comment",
            title: t("community.page.emptyTitle"),
            text: t("community.page.emptyText"),
          }}
        />
      )}
    </>
  );
}

export default CommunityPage;