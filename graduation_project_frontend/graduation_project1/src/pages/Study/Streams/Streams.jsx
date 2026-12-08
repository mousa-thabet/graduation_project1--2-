import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useLocation, useNavigate, useOutletContext } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import StudyHeader from "../StudyHeader/StudyHeader.jsx";
import EmptyState from "../EmptyState/EmptyState.jsx";
import StreamCard from "./StreamCard/StreamCard.jsx";
import GoLiveDialog from "./GoLiveDialog/GoLiveDialog.jsx";
import { useNow } from "../../../hooks/useNow.js";
import { extractStudyRoomError, translateStudyRoomMessage } from "../../../api/studyRoomErrors.js";
import "./Streams.css";

const TABS = ["live", "recorded"];

/**
 * صفحة غرف الدراسة والبثوث (/study/streams): المباشرة الآن والمنتهية من Backend.
 */
function Streams() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const { streams } = useOutletContext();
  const [tab, setTab] = useState("live");
  const wantsToGoLive = Boolean(location.state?.goLive);
  const myLive =
    streams.rooms.find((room) => room.isMine) ??
    (streams.activeRoom?.isMine ? streams.activeRoom : null);
  const [isStarting, setIsStarting] = useState(() => wantsToGoLive && !myLive);
  const [isCreating, setIsCreating] = useState(false);
  const [createError, setCreateError] = useState("");
  const now = useNow(tab === "live");

  const list =
    tab === "live"
      ? streams.rooms
      : [...streams.recordings].sort((a, b) => (b.endedAt ?? 0) - (a.endedAt ?? 0));

  useEffect(() => {
    if (!wantsToGoLive) return;
    if (myLive) navigate(`/study/streams/live/${myLive.id}`, { replace: true });
    else navigate(".", { replace: true, state: null });
  }, [wantsToGoLive, myLive, navigate]);

  async function handleStart(options) {
    if (isCreating) return;
    setIsCreating(true);
    setCreateError("");
    try {
      const roomId = await streams.goLive(options);
      setIsStarting(false);
      if (roomId) navigate(`/study/streams/live/${roomId}`);
    } catch (err) {
      setCreateError(translateStudyRoomMessage(t, extractStudyRoomError(err).formError));
    } finally {
      setIsCreating(false);
    }
  }

  const activeLoading =
    tab === "live"
      ? streams.isLoading && !streams.hasLoaded
      : streams.isEndedLoading && !streams.endedLoaded;
  const activeError = tab === "live" ? streams.error : streams.endedError;

  return (
    <>
      <StudyHeader title={t("studyApp.nav.streams")}>
        <div className="study-tabs" role="tablist">
          {TABS.map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={tab === item}
              className="study-tabs__tab"
              onClick={() => setTab(item)}
            >
              {item === "recorded" ? t("studyApp.streams.endedTabLabel") : t(`studyApp.streams.tabs.${item}`)}
              {item === "live" && <span className="streams-count">{streams.rooms.length}</span>}
            </button>
          ))}
        </div>
      </StudyHeader>

      {/* افتح بثك، أو ارجع لبثك الشغال */}
      <section className={`streams-hero ${myLive ? "is-live" : ""}`}>
        <span className="streams-hero__icon">
          <Icon name="radio" size={24} />
        </span>
        <div className="streams-hero__text">
          <strong>{myLive ? t("studyApp.streams.hero.liveTitle") : t("studyApp.streams.hero.title")}</strong>
          <span>{myLive ? myLive.title : t("studyApp.streams.hero.text")}</span>
        </div>
        {myLive ? (
          <Link to={`/study/streams/live/${myLive.id}`} className="streams-hero__button">
            {t("studyApp.streams.hero.back")}
          </Link>
        ) : (
          <button
            type="button"
            className="streams-hero__button"
            onClick={() => {
              setCreateError("");
              setIsStarting(true);
            }}
          >
            <span className="streams-hero__dot" aria-hidden="true" />
            {t("studyApp.streams.hero.button")}
          </button>
        )}
      </section>

      {activeLoading && list.length === 0 ? (
        <EmptyState icon="radio" title={t("studyApp.streams.loading")} />
      ) : activeError && list.length === 0 ? (
        <EmptyState
          icon="radio"
          title={t("studyApp.streams.serverErrors.requestFailed")}
          text={translateStudyRoomMessage(t, activeError.formError)}
        >
          <button
            type="button"
            className="streams-hero__button"
            onClick={() => streams.reload().catch(() => {})}
          >
            {t("studyApp.streams.retry")}
          </button>
        </EmptyState>
      ) : list.length > 0 ? (
        <div className="stream-grid">
          {list.map((item) => (
            <StreamCard key={item.id} stream={item} isLive={tab === "live"} now={now} />
          ))}
        </div>
      ) : (
        <EmptyState
          icon={tab === "live" ? "radio" : "film"}
          title={t(`studyApp.streams.empty.${tab}`)}
          text={t(`studyApp.streams.empty.${tab}Text`)}
        />
      )}

      {isStarting && (
        <GoLiveDialog
          isSubmitting={isCreating}
          submitError={createError}
          onStart={handleStart}
          onClose={() => {
            if (!isCreating) {
              setCreateError("");
              setIsStarting(false);
            }
          }}
        />
      )}
    </>
  );
}

export default Streams;
