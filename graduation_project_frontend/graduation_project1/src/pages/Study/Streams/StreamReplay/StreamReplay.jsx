import { useTranslation } from "react-i18next";
import { Link, useOutletContext, useParams } from "react-router";
import StudyHeader from "../../StudyHeader/StudyHeader.jsx";
import EmptyState from "../../EmptyState/EmptyState.jsx";
import "../StreamRoom/StreamRoom.css";
import "./StreamReplay.css";

/**
 * صفحة مشاهدة البث المسجّل: الخادم لا يدعم تشغيل/رفع تسجيلات الفيديو بعد انتهاء الغرفة.
 */
function StreamReplay() {
  const { t } = useTranslation();
  const { recordingId } = useParams();
  const { streams } = useOutletContext();
  const room = streams.findRoom(recordingId);

  return (
    <>
      <StudyHeader title={room?.title || t("studyApp.nav.streams")} backTo="/study/streams" />
      <EmptyState
        icon="film"
        title={room ? room.title : t("studyApp.streams.replay.notFound")}
        text={t("studyApp.streams.replayUnsupported")}
      >
        <Link to="/study/streams" className="room-ended__link">
          {t("studyApp.streams.room.backToStreams")}
        </Link>
      </EmptyState>
    </>
  );
}

export default StreamReplay;
