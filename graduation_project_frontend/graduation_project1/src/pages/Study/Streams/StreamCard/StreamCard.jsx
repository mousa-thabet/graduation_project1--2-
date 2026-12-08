import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import Icon from "../../../../components/Icon/Icon.jsx";
import Avatar from "../../../../components/Avatar/Avatar.jsx";
import StreamThumb from "../StreamThumb/StreamThumb.jsx";
import { formatCount, formatTimeAgo } from "../../../../utils/format.js";
import { formatDuration, getRoomTimer } from "../../../../utils/streams.js";
import "./StreamCard.css";

/**
 * بطاقة غرفة دراسة: صورة افتراضية/واجهة، وصاحب الغرفة والعنوان والمؤقت المشترك.
 */
function StreamCard({ stream, isLive, now }) {
  const { t, i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const timer = isLive ? getRoomTimer(stream, now) : null;
  const path =
    isLive || stream.isServerEnded
      ? `/study/streams/live/${stream.id}`
      : `/study/streams/replay/${stream.id}`;

  return (
    <Link to={path} className={`stream-card ${stream.isMine ? "is-mine" : ""}`}>
      <StreamThumb stream={stream} className="stream-card__cover">
        {isLive ? (
          <>
            <span className="stream-badge stream-badge--live">{t("studyApp.streams.live")}</span>
            <span className="stream-card__viewers">
              <Icon name="eye" size={14} />
              {formatCount(stream.activeParticipantCount ?? stream.viewers ?? 0, language)}
            </span>
            <span className={`stream-card__timer is-${timer.phase}`}>
              {t(`studyApp.streams.phases.${timer.phase}`)} ·{" "}
              <span dir="ltr">{formatDuration(timer.secondsLeft)}</span>
            </span>
          </>
        ) : (
          <>
            <span className="stream-card__play" aria-hidden="true">
              <Icon name={stream.isServerEnded ? "radio" : "play"} size={22} />
            </span>
            {stream.duration > 0 && (
              <span className="stream-card__duration" dir="ltr">
                {formatDuration(Math.round(stream.duration * 60))}
              </span>
            )}
          </>
        )}

        {stream.isMine && (
          <span className={`stream-card__mine ${isLive ? "is-live" : ""}`}>{t("studyApp.streams.yours")}</span>
        )}
      </StreamThumb>

      <div className="stream-card__body">
        <span className="stream-card__avatar" aria-hidden="true">
          <Avatar person={stream.host} />
        </span>
        <div className="stream-card__text">
          <strong className="stream-card__title" dir="auto">
            {stream.title}
          </strong>
          <span className="stream-card__meta">
            {stream.host?.name && (
              <>
                <bdi>{stream.host.name}</bdi> ·{" "}
              </>
            )}
            {isLive || stream.isServerEnded
              ? t("studyApp.streams.plan", {
                  focus: stream.timer?.focus ?? stream.focusMinutes ?? 25,
                  break: stream.timer?.break ?? stream.breakMinutes ?? 5,
                })
              : `${t("studyApp.streams.views", { count: stream.views ?? 0 })} · ${formatTimeAgo(stream.endedAt, language)}`}
            {!isLive && stream.isServerEnded && stream.endedAt && (
              <> · {formatTimeAgo(stream.endedAt, language)}</>
            )}
          </span>
        </div>
      </div>
    </Link>
  );
}

export default StreamCard;
