import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useOutletContext } from "react-router";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import BranchPicker, { CommunityJoinButton } from "../BranchPicker/BranchPicker.jsx";
import { communityPath, localName } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { translateCommunityMessage } from "../../../api/communityErrors.js";
import { formatCount } from "../../../utils/format.js";
import "./Explore.css";

// كم فرع بيبيّن بالبطاقة (والباقي "+5")
const BRANCH_PREVIEW = 4;

/**
 * المجتمعات: /community/explore
 * يعرض المجتمعات والفروع الفعلية من Backend مع إدارة العضويات.
 */
function Explore() {
  const { t, i18n } = useTranslation();
  const { feed, memberships } = useOutletContext();
  const serverCommunities = useServerCommunities();
  const [pickingId, setPickingId] = useState(null);
  const language = i18n.resolvedLanguage;

  const picking = pickingId
    ? serverCommunities.communities.find((c) => c.id === pickingId) ?? null
    : null;

  const postsIn = (communityId) => feed.posts.filter((post) => post.communityId === communityId).length;
  const actionErrorText = memberships.actionError
    ? translateCommunityMessage(t, memberships.actionError.formError)
    : "";

  return (
    <>
      <StudyHeader title={t("community.nav.explore")} />

      <p className="explore__intro">{t("community.explore.intro")}</p>

      {actionErrorText && (
        <p className="explore__intro" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
          {actionErrorText}
        </p>
      )}

      {serverCommunities.isLoading && serverCommunities.communities.length === 0 ? (
        <p className="explore__intro">{t("community.server.loading")}</p>
      ) : serverCommunities.error && serverCommunities.communities.length === 0 ? (
        <div className="explore__intro" role="alert">
          <p>{translateCommunityMessage(t, serverCommunities.error.formError)}</p>
          <button
            type="button"
            className="explore-card__browse"
            onClick={() => serverCommunities.reload().catch(() => {})}
          >
            {t("community.server.retry")}
          </button>
        </div>
      ) : serverCommunities.communities.length === 0 ? (
        <p className="explore__intro">{t("community.server.empty")}</p>
      ) : (
        <ul className="explore">
          {serverCommunities.communities.map((community) => {
            const loadedBranches = serverCommunities.branchesByCommunity[community.id] ?? community.branches ?? [];
            const totalBranches = Math.max(community.branchCount ?? 0, loadedBranches.length);
            const enrichedCommunity = { ...community, branches: loadedBranches };

            return (
              <li key={community.id} className="explore-card" style={{ "--track": community.color }}>
                <Link to={communityPath(community.id)} className="explore-card__main">
                  <span className="explore-card__icon">
                    <CommunityIcon name={community.icon ?? community.id} size={26} />
                  </span>

                  <span className="explore-card__text">
                    <strong className="explore-card__name">{localName(community, language)}</strong>
                    <span className="explore-card__description">
                      {community.description[language] ?? community.description.en ?? community.description.ar}
                    </span>
                    <span className="explore-card__stats">
                      {t("community.membersCount", {
                        value: formatCount(community.memberCount ?? community.members ?? 0, language),
                      })}
                      <span aria-hidden="true">·</span>
                      {t("community.postsCount", { value: postsIn(community.id) })}
                      {community.isGeneral && (
                        <>
                          <span aria-hidden="true">·</span>
                          {t("community.welcome.generalNote")}
                        </>
                      )}
                    </span>
                  </span>
                </Link>

                <div className="explore-card__join">
                  <CommunityJoinButton community={enrichedCommunity} onPick={() => setPickingId(community.id)} />
                </div>

                {totalBranches > 0 && (
                  <BranchPreview community={enrichedCommunity} totalBranches={totalBranches} onBrowse={() => setPickingId(community.id)} />
                )}
              </li>
            );
          })}
        </ul>
      )}

      {picking && <BranchPicker community={picking} onClose={() => setPickingId(null)} />}

      <Link to="/community/branch-requests" className="explore-badges">
        <span className="explore-badges__icon">
          <CommunityIcon name="branch" size={24} />
        </span>
        <span>
          <strong>{t("community.branchRequests.title")}</strong>
          <span>{t("community.branchRequests.exploreText")}</span>
        </span>
      </Link>

      <Link to="/community/badges" className="explore-badges">
        <span className="explore-badges__icon">
          <CommunityIcon name="badge" size={24} />
        </span>
        <span>
          <strong>{t("community.explore.badgesTitle")}</strong>
          <span>{t("community.explore.badgesText")}</span>
        </span>
      </Link>
    </>
  );
}

function BranchPreview({ community, totalBranches, onBrowse }) {
  const { t, i18n } = useTranslation();
  const { memberships } = useOutletContext();
  const language = i18n.resolvedLanguage;
  const joinedIds = memberships.joinedBranchesOf(community.id);

  // بناء معاينة الفروع المنضم لها من الكتالوج أو من membership DTOs
  const joinedFromMembership = (memberships.branchMemberships ?? [])
    .filter((m) => m.communityId === community.id)
    .map((m) => ({
      id: m.branchId,
      communityId: m.communityId,
      name: { ar: m.branchNameAr ?? "", en: m.branchNameEn ?? "" },
    }));

  const pool =
    community.branches.length > 0
      ? joinedIds.length > 0
        ? community.branches.filter((branch) => joinedIds.includes(branch.id))
        : community.branches
      : joinedFromMembership;

  const shown = pool.slice(0, BRANCH_PREVIEW);
  const restCount = (joinedIds.length > 0 ? joinedIds.length : totalBranches) - shown.length;

  return (
    <div className="explore-card__branches">
      <span className="explore-card__branches-count">
        <CommunityIcon name="branch" size={15} />
        {t("branches.count", { count: totalBranches })}
      </span>

      {shown.map((branch) => (
        <Link
          key={branch.id}
          to={communityPath(community.id, branch.id)}
          className={`explore-chip ${joinedIds.includes(branch.id) ? "is-joined" : ""}`}
          dir="auto"
        >
          {localName(branch, language)}
        </Link>
      ))}
      {restCount > 0 && <span className="explore-chip explore-chip--more">{t("branches.more", { count: restCount })}</span>}

      <button type="button" className="explore-card__browse" onClick={onBrowse}>
        {t(memberships.isJoined(community.id) ? "branches.manage" : "branches.browse")}
      </button>
    </div>
  );
}

export default Explore;
