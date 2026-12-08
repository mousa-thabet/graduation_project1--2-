import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import Icon from "../../../../components/Icon/Icon.jsx";
import Avatar from "../../../../components/Avatar/Avatar.jsx";
import { formatDuration } from "../../../../utils/streams.js";
import { extractStudyRoomError, translateStudyRoomMessage } from "../../../../api/studyRoomErrors.js";

const MAX_MESSAGE = 200;

/**
 * دردشة غرفة الدراسة: تُفتح وقت الاستراحة، وتُغلق وقت التركيز أو عند انتهاء الغرفة.
 */
function RoomChat({ messages, isOpen, isEnded = false, secondsToOpen = 0, onSend }) {
  const { t } = useTranslation();
  const [text, setText] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [sendError, setSendError] = useState("");
  const listRef = useRef(null);

  useEffect(() => {
    const list = listRef.current;
    if (list) list.scrollTop = list.scrollHeight;
  }, [messages.length]);

  async function handleSubmit(event) {
    event.preventDefault();
    if (!isOpen || isSending || text.trim() === "") return;

    setIsSending(true);
    setSendError("");
    try {
      await onSend(text.trim());
      setText("");
    } catch (err) {
      setSendError(translateStudyRoomMessage(t, extractStudyRoomError(err).formError));
    } finally {
      setIsSending(false);
    }
  }

  return (
    <div className="room-chat">
      <ul ref={listRef} className="room-chat__list" aria-live="polite">
        {messages.length === 0 && <li className="room-chat__empty">{t("studyApp.streams.room.chatEmpty")}</li>}

        {messages.map((message) => (
          <li key={message.id} className={`room-message ${message.isMine ? "is-mine" : ""}`}>
            <span className="room-message__avatar" aria-hidden="true">
              <Avatar person={message.author} />
            </span>
            <div className="room-message__body">
              <strong dir="auto">{message.author?.name || ""}</strong>
              <p>{message.text}</p>
            </div>
          </li>
        ))}
      </ul>

      {!isOpen && !isEnded && (
        <div className="room-chat__locked">
          <Icon name="lock" size={16} />
          <span>{t("studyApp.streams.room.chatLocked")}</span>
          <span className="room-chat__opens">
            {t("studyApp.streams.room.chatOpensIn")} <bdi dir="ltr">{formatDuration(secondsToOpen)}</bdi>
          </span>
        </div>
      )}

      {sendError && (
        <p role="alert" style={{ padding: "4px 12px", color: "var(--color-danger, #dc2626)", fontSize: "13px" }}>
          {sendError}
        </p>
      )}

      <form className="room-chat__form" onSubmit={handleSubmit}>
        <input
          type="text"
          value={text}
          maxLength={MAX_MESSAGE}
          disabled={!isOpen || isSending}
          placeholder={t("studyApp.streams.room.chatPlaceholder")}
          aria-label={t("studyApp.streams.room.chatPlaceholder")}
          onChange={(event) => {
            setText(event.target.value);
            if (sendError) setSendError("");
          }}
        />
        <button
          type="submit"
          aria-label={t("studyApp.streams.room.send")}
          disabled={!isOpen || isSending || text.trim() === ""}
        >
          <Icon name="send" size={18} />
        </button>
      </form>
    </div>
  );
}

export default RoomChat;
