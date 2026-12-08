import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useOutletContext, useParams } from "react-router";
import Icon from "../../../../components/Icon/Icon.jsx";
import Avatar from "../../../../components/Avatar/Avatar.jsx";
import ReportDialog from "../../../../components/ReportDialog/ReportDialog.jsx";
import StudyHeader from "../../StudyHeader/StudyHeader.jsx";
import EmptyState from "../../EmptyState/EmptyState.jsx";
import RoomChat from "./RoomChat.jsx";
import { REACTIONS } from "../../../../data/studyRooms.js";
import { profilePath } from "../../../../data/studyPeople.js";
import { useNow } from "../../../../hooks/useNow.js";
import { extractStudyRoomError, translateStudyRoomMessage } from "../../../../api/studyRoomErrors.js";
import { deviceErrorKey, formatDuration, getRoomTimer } from "../../../../utils/streams.js";
import { formatCount, formatTimeAgo } from "../../../../utils/format.js";
import { playChime } from "../../../../utils/ambientSound.js";
import "../StreamCard/StreamCard.css";
import "./StreamRoom.css";

const REACTION_TIME = 2200;
const TOAST_TIME = 3000;
const POLL_INTERVAL_MS = 5000;

function LiveVideo({ stream }) {
  const videoRef = useRef(null);

  useEffect(() => {
    if (videoRef.current) videoRef.current.srcObject = stream;
  }, [stream]);

  return <video ref={videoRef} className="room-video is-mirrored" autoPlay muted playsInline />;
}

function PersonTile({ person, stream, cam, mic, label }) {
  return (
    <li className={`room-tile ${cam ? "is-cam" : ""}`}>
      {cam && stream ? (
        <LiveVideo stream={stream} />
      ) : (
        <span className="room-tile__avatar" aria-hidden="true">
          <Avatar person={person} />
        </span>
      )}
      <span className="room-tile__name">
        <Icon name={mic ? "mic" : "micOff"} size={12} />
        <bdi>{label ?? person.name}</bdi>
      </span>
    </li>
  );
}

/**
 * غرفة الدراسة المباشرة (مربوطة بـ /api/study-rooms): التفاصيل، المشاركون، الدردشة، الانضمام والمغادرة والإنهاء.
 */
function StreamRoom() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { roomId } = useParams();
  const { streams, profile } = useOutletContext();
  const [panel, setPanel] = useState("chat");
  const [reactions, setReactions] = useState([]);
  const [toasts, setToasts] = useState([]);
  const [isConfirmingEnd, setIsConfirmingEnd] = useState(false);
  const [isReporting, setIsReporting] = useState(false);
  const [isFullscreen, setIsFullscreen] = useState(false);
  const [isExpanded, setIsExpanded] = useState(false);

  const [detailLoading, setDetailLoading] = useState(true);
  const [detailError, setDetailError] = useState(null);
  const [actionError, setActionError] = useState("");
  const [isLeavingOrEnding, setIsLeavingOrEnding] = useState(false);
  const [reloadNonce, setReloadNonce] = useState(0);

  const phaseRef = useRef(null);
  const stageRef = useRef(null);
  const autoJoinedRef = useRef("");

  const room = streams.findRoom(roomId);
  const isLive = Boolean(room?.isLive);
  const now = useNow(isLive);
  const timer = room ? getRoomTimer(room, isLive ? now : room.endedAt ?? now) : null;
  const isHost = Boolean(room?.isMine);
  const isInRoom = Boolean(room?.isParticipant || streams.activeRoom?.id === roomId);
  const { myMedia, loadRoomDetail, loadMessages, join } = streams;
  const language = i18n.resolvedLanguage;

  function showToast(text) {
    const id = crypto.randomUUID();
    setToasts((current) => [...current, { id, text }]);
    setTimeout(() => setToasts((current) => current.filter((toast) => toast.id !== id)), TOAST_TIME);
  }

  // جلب تفاصيل الغرفة
  useEffect(() => {
    if (!roomId) return;
    let active = true;
    setDetailLoading(true);
    setDetailError(null);

    loadRoomDetail(roomId, { force: true })
      .catch((err) => {
        if (!active) return;
        setDetailError(extractStudyRoomError(err));
      })
      .finally(() => {
        if (active) setDetailLoading(false);
      });

    return () => {
      active = false;
    };
  }, [loadRoomDetail, reloadNonce, roomId]);

  // الانضمام التلقائي للغرفة المباشرة وتحميل الرسائل
  useEffect(() => {
    if (!room || !roomId) return;
    if (room.isLive && !room.isMine && !room.isParticipant && autoJoinedRef.current !== roomId) {
      autoJoinedRef.current = roomId;
      join(roomId).catch((err) => {
        setActionError(translateStudyRoomMessage(t, extractStudyRoomError(err).formError));
      });
      return;
    }

    if (room.isParticipant || room.isMine) {
      loadMessages(roomId, { force: true }).catch(() => {});
    }
  }, [join, loadMessages, room, roomId, t]);

  // تحديث دوري للمشاركين والرسائل أثناء البث
  useEffect(() => {
    if (!roomId || !isLive) return;
    const interval = setInterval(() => {
      loadRoomDetail(roomId, { force: true }).catch(() => {});
      if (isInRoom || isHost) {
        loadMessages(roomId, { force: true }).catch(() => {});
      }
    }, POLL_INTERVAL_MS);
    return () => clearInterval(interval);
  }, [isHost, isInRoom, isLive, loadMessages, loadRoomDetail, roomId]);

  useEffect(() => {
    if (!timer || !isLive) return;
    if (phaseRef.current && phaseRef.current !== timer.phase) {
      playChime();
      showToast(t(timer.phase === "break" ? "studyApp.streams.room.breakStarted" : "studyApp.streams.room.focusStarted"));
    }
    phaseRef.current = timer.phase;
  }, [isLive, t, timer]);

  function addReaction(emoji) {
    const id = crypto.randomUUID();
    setReactions((current) => [...current, { id, emoji, x: 10 + Math.random() * 80 }]);
    setTimeout(() => setReactions((current) => current.filter((item) => item.id !== id)), REACTION_TIME);
  }

  useEffect(() => {
    function handleChange() {
      setIsFullscreen(Boolean(stageRef.current) && document.fullscreenElement === stageRef.current);
    }
    document.addEventListener("fullscreenchange", handleChange);
    return () => document.removeEventListener("fullscreenchange", handleChange);
  }, []);

  useEffect(() => {
    function handleKeyDown(event) {
      const isTyping = ["INPUT", "TEXTAREA"].includes(event.target.tagName);
      if (event.code === "KeyF" && !isTyping && !event.ctrlKey && !event.metaKey) toggleFullscreen();
      if (event.key === "Escape") setIsExpanded(false);
    }
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  });

  useEffect(() => {
    if (!isConfirmingEnd) return;
    const timeout = setTimeout(() => setIsConfirmingEnd(false), TOAST_TIME);
    return () => clearTimeout(timeout);
  }, [isConfirmingEnd]);

  async function toggleFullscreen() {
    if (!stageRef.current) return;
    if (document.fullscreenElement) {
      document.exitFullscreen();
      return;
    }
    if (isExpanded) {
      setIsExpanded(false);
      return;
    }
    try {
      await stageRef.current.requestFullscreen();
    } catch {
      setIsExpanded(true);
    }
  }

  async function handleCam() {
    try {
      await streams.toggleCam();
    } catch (error) {
      showToast(t(`studyApp.streams.goLive.errors.${deviceErrorKey(error)}`));
    }
  }

  async function handleLeave() {
    if (isLeavingOrEnding) return;
    setIsLeavingOrEnding(true);
    setActionError("");
    try {
      await streams.leave(room.id);
      navigate("/study/streams");
    } catch (err) {
      setActionError(translateStudyRoomMessage(t, extractStudyRoomError(err).formError));
    } finally {
      setIsLeavingOrEnding(false);
    }
  }

  async function handleEnd() {
    if (isLeavingOrEnding) return;
    if (!isConfirmingEnd) {
      setIsConfirmingEnd(true);
      return;
    }
    setIsLeavingOrEnding(true);
    setActionError("");
    try {
      await streams.endStream(room.id);
      navigate("/study/streams");
    } catch (err) {
      setActionError(translateStudyRoomMessage(t, extractStudyRoomError(err).formError));
      setIsConfirmingEnd(false);
    } finally {
      setIsLeavingOrEnding(false);
    }
  }

  if (detailLoading && !room) {
    return (
      <>
        <StudyHeader title={t("studyApp.nav.streams")} backTo="/study/streams" />
        <EmptyState icon="radio" title={t("studyApp.streams.loadingRoom")} />
      </>
    );
  }

  if (!room) {
    const isNotFound = !detailError || detailError.status === 404 || detailError.status === 400;
    return (
      <>
        <StudyHeader title={t("studyApp.nav.streams")} backTo="/study/streams" />
        <EmptyState
          icon="radio"
          title={isNotFound ? t("studyApp.streams.room.ended") : t("studyApp.streams.serverErrors.requestFailed")}
          text={isNotFound ? t("studyApp.streams.room.endedText") : translateStudyRoomMessage(t, detailError.formError)}
        >
          {isNotFound ? (
            <Link to="/study/streams" className="room-ended__link">
              {t("studyApp.streams.room.backToStreams")}
            </Link>
          ) : (
            <button type="button" className="room-ended__link" onClick={() => setReloadNonce((n) => n + 1)}>
              {t("studyApp.streams.retry")}
            </button>
          )}
        </EmptyState>
      </>
    );
  }

  const isBig = isFullscreen || isExpanded;
  const participants = room.participants ?? [];
  const peopleCount = Math.max(participants.length, room.activeParticipantCount ?? 0);
  const myUserId = profile.me?.id;
  const otherParticipants = participants.filter(
    (p) => !myUserId || String(p.id).toLowerCase() !== String(myUserId).toLowerCase(),
  );
  const hostDisplay = isHost ? profile.me : room.host;

  return (
    <>
      <StudyHeader title={room.title} backTo="/study/streams" />

      <section
        ref={stageRef}
        className={`room-stage ${isBig ? "is-big" : ""} ${isExpanded ? "is-expanded" : ""}`}
        aria-label={room.title}
        onDoubleClick={toggleFullscreen}
      >
        {isLive && myMedia.cam && myMedia.stream ? (
          <LiveVideo stream={myMedia.stream} />
        ) : (
          <div className="room-stage__off">
            <span className="room-stage__avatar">
              <Avatar person={hostDisplay} />
            </span>
            <span>
              {isLive
                ? t("studyApp.streams.room.camOff")
                : t("studyApp.streams.endedSummary", {
                    time: formatTimeAgo(room.endedAt ?? room.startedAt, language),
                  })}
            </span>
          </div>
        )}

        <div className="room-stage__top">
          <span className="stream-badge stream-badge--live">
            {isLive ? t("studyApp.streams.live") : t("studyApp.streams.endedTabLabel")}
          </span>
          <span className="room-stage__pill" dir="ltr">
            {formatDuration(
              Math.max(0, Math.floor(((isLive ? now : room.endedAt ?? now) - room.startedAt) / 1000)),
            )}
          </span>
          {room.isRecorded && (
            <span className="room-stage__pill room-stage__pill--rec">{t("studyApp.streams.room.recording")}</span>
          )}
          <span className="room-stage__pill room-stage__viewers">
            <Icon name="eye" size={14} />
            {formatCount(peopleCount, language)}
          </span>
        </div>

        {isLive && timer && (
          <div className={`room-timer is-${timer.phase}`} role="timer">
            <span className="room-timer__phase">{t(`studyApp.streams.phases.${timer.phase}`)}</span>
            <strong dir="ltr">{formatDuration(timer.secondsLeft)}</strong>
            <span className="room-timer__round">{t("studyApp.streams.round", { count: timer.round })}</span>
          </div>
        )}

        <button
          type="button"
          className="room-stage__size"
          aria-label={isBig ? t("studyApp.streams.room.exitFullscreen") : t("studyApp.streams.room.fullscreen")}
          title={`${isBig ? t("studyApp.streams.room.exitFullscreen") : t("studyApp.streams.room.fullscreen")} (F)`}
          onClick={toggleFullscreen}
          onDoubleClick={(event) => event.stopPropagation()}
        >
          <Icon name={isBig ? "x" : "maximize"} size={18} />
        </button>

        <div className="room-reactions" aria-hidden="true">
          {reactions.map((item) => (
            <span key={item.id} className="room-reaction" style={{ "--x": `${item.x}%` }}>
              {item.emoji}
            </span>
          ))}
        </div>
      </section>

      <div className="room-info">
        <Link to={profilePath(room.host?.handle || "me")} className="room-host">
          <span className="room-host__avatar" aria-hidden="true">
            <Avatar person={hostDisplay} />
          </span>
          <span className="room-host__text">
            <strong dir="auto">{hostDisplay?.name || ""}</strong>
            <span>{t("studyApp.streams.plan", { focus: room.focusMinutes, break: room.breakMinutes })}</span>
          </span>
        </Link>
      </div>

      {actionError && (
        <p className="study-aside__meta" role="alert" style={{ padding: "8px 16px", color: "var(--color-danger, #dc2626)" }}>
          {actionError}
        </p>
      )}

      {isLive && (
        <p style={{ padding: "4px 16px 8px", fontSize: "13px", color: "var(--color-text-muted)" }}>
          {t("studyApp.streams.mediaUnsupportedNote")}
        </p>
      )}

      {isLive && (
        <ul className="room-tiles" aria-label={t("studyApp.streams.room.people", { count: peopleCount })}>
          {(isInRoom || isHost) && (
            <PersonTile
              person={profile.me}
              stream={myMedia.stream}
              cam={myMedia.cam}
              mic={myMedia.mic}
              label={t("studyApp.streams.room.you")}
            />
          )}
          {otherParticipants.map((person) => (
            <PersonTile key={person.id} person={person} cam={person.cam} mic={person.mic} />
          ))}
        </ul>
      )}

      {isLive && (
        <div className="room-controls">
          <button
            type="button"
            className={`room-control ${myMedia.mic ? "is-on" : ""}`}
            aria-pressed={myMedia.mic}
            aria-label={t("studyApp.streams.room.mic")}
            title={t("studyApp.streams.room.mic")}
            onClick={streams.toggleMic}
          >
            <Icon name={myMedia.mic ? "mic" : "micOff"} size={20} />
          </button>
          <button
            type="button"
            className={`room-control ${myMedia.cam ? "is-on" : ""}`}
            aria-pressed={myMedia.cam}
            aria-label={t("studyApp.streams.room.cam")}
            title={t("studyApp.streams.room.cam")}
            onClick={handleCam}
          >
            <Icon name={myMedia.cam ? "video" : "videoOff"} size={20} />
          </button>

          <div className="room-controls__reactions" role="group" aria-label={t("studyApp.streams.room.react")}>
            {REACTIONS.map((emoji) => (
              <button key={emoji} type="button" className="room-react" onClick={() => addReaction(emoji)}>
                {emoji}
              </button>
            ))}
          </div>

          {!isHost && (
            <button
              type="button"
              className="room-control"
              aria-label={t("studyApp.streams.room.report")}
              title={t("studyApp.streams.room.report")}
              onClick={() => setIsReporting(true)}
            >
              <Icon name="flag" size={18} />
            </button>
          )}

          {isHost ? (
            <button type="button" className="room-leave" disabled={isLeavingOrEnding} onClick={handleEnd}>
              {isLeavingOrEnding
                ? t("studyApp.streams.ending")
                : isConfirmingEnd
                  ? t("studyApp.streams.room.confirmEnd")
                  : t("studyApp.streams.room.end")}
            </button>
          ) : (
            <button type="button" className="room-leave" disabled={isLeavingOrEnding} onClick={handleLeave}>
              <Icon name="logOut" size={18} />
              {t("studyApp.streams.room.leave")}
            </button>
          )}
        </div>
      )}

      <section className="room-panel">
        <div className="room-panel__tabs" role="tablist">
          {["chat", "people"].map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={panel === item}
              className="room-panel__tab"
              onClick={() => setPanel(item)}
            >
              {item === "chat"
                ? t("studyApp.streams.room.chat")
                : t("studyApp.streams.room.people", { count: peopleCount })}
            </button>
          ))}
        </div>

        {panel === "chat" ? (
          <RoomChat
            messages={room.messages ?? []}
            isOpen={isLive && timer?.phase === "break"}
            isEnded={!isLive}
            secondsToOpen={timer?.secondsLeft ?? 0}
            onSend={(text) => streams.sendMessage(room.id, text)}
          />
        ) : (
          <ul className="room-people">
            {participants.length === 0 ? (
              <li className="room-person">
                <span className="room-person__avatar" aria-hidden="true">
                  <Avatar person={hostDisplay} />
                </span>
                <bdi>{hostDisplay?.name || ""}</bdi>
                <span className="room-person__badge">{t("studyApp.streams.room.host")}</span>
              </li>
            ) : (
              participants.map((person) => {
                const isSelf =
                  myUserId && String(person.id).toLowerCase() === String(myUserId).toLowerCase();
                const isPersonHost = String(person.role).toLowerCase() === "host";
                return (
                  <li key={person.id} className="room-person">
                    <span className="room-person__avatar" aria-hidden="true">
                      <Avatar person={isSelf ? profile.me : person} />
                    </span>
                    <bdi>{isSelf ? profile.me.name : person.name}</bdi>
                    {isPersonHost && <span className="room-person__badge">{t("studyApp.streams.room.host")}</span>}
                    {isSelf && !isPersonHost && (
                      <span className="room-person__badge">{t("studyApp.streams.room.you")}</span>
                    )}
                    <span className="room-person__devices">
                      <Icon name={person.mic ? "mic" : "micOff"} size={14} />
                      <Icon name={person.cam ? "video" : "videoOff"} size={14} />
                    </span>
                  </li>
                );
              })
            )}
          </ul>
        )}
      </section>

      <div className="room-toasts" role="status">
        {[
          ...(isInRoom ? streams.notices.map((notice) => ({ id: notice.id, text: t(notice.key, notice.values) })) : []),
          ...toasts,
        ].map((toast) => (
          <div key={toast.id} className="room-toast">
            {toast.text}
          </div>
        ))}
      </div>

      {isReporting && (
        <ReportDialog
          onSubmit={() => {
            setIsReporting(false);
            showToast(t("studyApp.profile.reported"));
          }}
          onClose={() => setIsReporting(false)}
        />
      )}
    </>
  );
}

export default StreamRoom;
