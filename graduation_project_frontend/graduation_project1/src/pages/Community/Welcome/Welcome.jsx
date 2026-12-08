import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useOutletContext } from "react-router";
import Logo from "../../../components/Logo/Logo.jsx";
import Icon from "../../../components/Icon/Icon.jsx";
import CommunityIcon from "../../../components/CommunityIcon/CommunityIcon.jsx";
import { BranchList } from "../BranchPicker/BranchPicker.jsx";
import { localName } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { extractCommunityError, translateCommunityMessage } from "../../../api/communityErrors.js";
import { formatCount } from "../../../utils/format.js";
import "./Welcome.css";

/**
 * أول دخول للتواصل: "شو بيهمك؟" مربوط بـ Backend المجتمعات والفروع والانضمام الفعلي.
 */
function Welcome() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { memberships } = useOutletContext();
  const serverCommunities = useServerCommunities();
  const language = i18n.resolvedLanguage;

  const [step, setStep] = useState(1);
  const [selected, setSelected] = useState([]);
  // الفروع المختارة: { communityId: [branchId, ...] }
  const [branches, setBranches] = useState({});
  const [isSaving, setIsSaving] = useState(false);
  const [submitError, setSubmitError] = useState("");
  const [loadingBranches, setLoadingBranches] = useState(false);

  const chosen = serverCommunities.communities
    .filter((community) => selected.includes(community.id))
    .map((community) => ({
      ...community,
      branches:
        serverCommunities.branchesByCommunity[community.id] ?? community.branches ?? [],
    }));

  const { loadBranches, branchesByCommunity, communities: allServerCommunities } = serverCommunities;
  useEffect(() => {
    if (step !== 2 || selected.length === 0) return;
    const missing = allServerCommunities.filter(
      (c) =>
        selected.includes(c.id) &&
        (c.branchCount ?? 0) > 0 &&
        !Array.isArray(branchesByCommunity[c.id]),
    );
    if (missing.length === 0) return;

    let active = true;
    setLoadingBranches(true);
    Promise.all(missing.map((c) => loadBranches(c.id).catch(() => [])))
      .finally(() => {
        if (active) setLoadingBranches(false);
      });

    return () => {
      active = false;
    };
  }, [allServerCommunities, branchesByCommunity, loadBranches, selected, step]);

  function toggleCommunity(community) {
    setSubmitError("");
    setSelected((current) =>
      current.includes(community.id)
        ? current.filter((id) => id !== community.id)
        : [...current, community.id],
    );
  }

  function changeBranches(communityId, branchIds) {
    setBranches((current) => ({ ...current, [communityId]: branchIds }));
  }

  async function finish() {
    if (isSaving) return;
    setIsSaving(true);
    setSubmitError("");
    try {
      await memberships.completeOnboarding(selected, branches);
      navigate("/community", { replace: true });
    } catch (err) {
      setSubmitError(translateCommunityMessage(t, extractCommunityError(err).formError));
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <section className="welcome" aria-labelledby="welcome-title">
      <header className="welcome__head">
        <Logo />
        <ol className="welcome__steps" aria-label={t("community.welcome.steps")}>
          {[1, 2].map((item) => (
            <li
              key={item}
              className={item <= step ? "is-done" : ""}
              aria-current={item === step ? "step" : undefined}
            >
              {item}
            </li>
          ))}
        </ol>
      </header>

      {step === 1 ? (
        <>
          <h1 id="welcome-title" className="welcome__title">
            {t("community.welcome.title")}
          </h1>
          <p className="welcome__text">{t("community.welcome.text")}</p>

          {serverCommunities.isLoading && serverCommunities.communities.length === 0 ? (
            <p className="welcome__text">{t("community.server.loading")}</p>
          ) : serverCommunities.error && serverCommunities.communities.length === 0 ? (
            <div className="welcome__text" role="alert">
              <p>{translateCommunityMessage(t, serverCommunities.error.formError)}</p>
              <button
                type="button"
                className="welcome__next"
                onClick={() => serverCommunities.reload().catch(() => {})}
              >
                {t("community.server.retry")}
              </button>
            </div>
          ) : (
            <ul className="welcome__grid">
              {serverCommunities.communities.map((community) => {
                const isSelected = selected.includes(community.id);

                return (
                  <li key={community.id}>
                    <button
                      type="button"
                      className={`welcome-card ${isSelected ? "is-selected" : ""} ${
                        community.isGeneral ? "welcome-card--general" : ""
                      }`}
                      style={{ "--track": community.color }}
                      aria-pressed={isSelected}
                      onClick={() => toggleCommunity(community)}
                    >
                      <span className="welcome-card__icon">
                        <CommunityIcon name={community.icon ?? community.id} size={26} />
                      </span>
                      <span className="welcome-card__check" aria-hidden="true">
                        <Icon name="check" size={14} strokeWidth={3} />
                      </span>
                      <strong className="welcome-card__name">{localName(community, language)}</strong>
                      <span className="welcome-card__description">
                        {community.description[language] ?? community.description.en ?? community.description.ar}
                      </span>
                      <span className="welcome-card__meta">
                        {community.isGeneral
                          ? t("community.welcome.generalNote")
                          : t("community.membersCount", {
                              value: formatCount(community.memberCount ?? community.members ?? 0, language),
                            })}
                      </span>
                    </button>
                  </li>
                );
              })}
            </ul>
          )}

          <footer className="welcome__footer">
            <span className="welcome__count">
              {selected.length > 0
                ? t("community.welcome.selected", { count: selected.length })
                : t("community.welcome.pickOne")}
            </span>
            <button
              type="button"
              className="welcome__next"
              disabled={selected.length === 0}
              onClick={() => setStep(2)}
            >
              {t("community.welcome.next")}
              <Icon name="arrowRight" size={18} className="welcome__arrow" />
            </button>
          </footer>
        </>
      ) : (
        <>
          <h1 id="welcome-title" className="welcome__title">
            {t("community.welcome.branchesTitle")}
          </h1>
          <p className="welcome__text">{t("branches.welcomeText")}</p>

          {loadingBranches && <p className="welcome__text">{t("community.server.loadingBranches")}</p>}

          <div className="welcome__branches">
            {chosen.map((community) => (
              <fieldset
                key={community.id}
                className="welcome-branches"
                style={{ "--track": community.color }}
              >
                <legend className="welcome-branches__title">
                  <span className="welcome-branches__icon">
                    <CommunityIcon name={community.icon ?? community.id} size={18} />
                  </span>
                  {localName(community, language)}
                </legend>

                {community.branches.length > 0 ? (
                  <BranchList
                    community={community}
                    selected={branches[community.id] ?? []}
                    onChange={(branchIds) => changeBranches(community.id, branchIds)}
                    className="branch-list--scroll"
                  />
                ) : (
                  <p className="welcome__text">{t("branches.count", { count: 0 })}</p>
                )}
              </fieldset>
            ))}
          </div>

          {submitError && (
            <p className="welcome__text" role="alert" style={{ color: "var(--color-danger, #dc2626)" }}>
              {submitError}
            </p>
          )}

          <footer className="welcome__footer">
            <button type="button" className="welcome__back" disabled={isSaving} onClick={() => setStep(1)}>
              {t("community.welcome.back")}
            </button>
            <button type="button" className="welcome__next" disabled={isSaving} onClick={finish}>
              {isSaving ? t("community.server.saving") : t("community.welcome.finish")}
              <Icon name="check" size={18} strokeWidth={2.5} />
            </button>
          </footer>

          <p className="welcome__later">{t("community.welcome.later")}</p>
        </>
      )}
    </section>
  );
}

export default Welcome;
