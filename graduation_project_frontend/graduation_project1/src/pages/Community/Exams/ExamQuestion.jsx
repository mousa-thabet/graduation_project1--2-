import { useCallback, useState } from "react";
import { useTranslation } from "react-i18next";
import Icon from "../../../components/Icon/Icon.jsx";
import Lightbox from "../../../components/Lightbox/Lightbox.jsx";
import { useMediaUrl } from "../../../hooks/useMediaUrl.js";
import { optionLetter } from "./examUtils.js";

function QuestionImage({ mediaId, alt }) {
  const { t } = useTranslation();
  const { url, isLoading } = useMediaUrl(mediaId);
  const [isOpen, setIsOpen] = useState(false);
  const close = useCallback(() => setIsOpen(false), []);

  if (isLoading) return <div className="exam-media__image is-loading" aria-hidden="true" />;
  if (!url) return null;

  return (
    <>
      <button
        type="button"
        className="exam-media__image"
        aria-label={t("community.exams.media.zoom")}
        title={t("community.exams.media.zoom")}
        onClick={() => setIsOpen(true)}
      >
        <img src={url} alt={alt} />
        <span className="exam-media__zoom" aria-hidden="true">
          <Icon name="maximize" size={16} />
        </span>
      </button>
      {isOpen && <Lightbox src={url} onClose={close} />}
    </>
  );
}

export function QuestionTable({ table }) {
  const [head, ...body] = table.hasHeader ? table.rows : [null, ...table.rows];

  return (
    <div className="exam-media__table">
      <table>
        {head && (
          <thead>
            <tr>
              {head.map((cell, index) => (
                <th key={index} dir="auto">
                  {cell}
                </th>
              ))}
            </tr>
          </thead>
        )}
        <tbody>
          {body.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {row.map((cell, index) => (
                <td key={index} dir="auto">
                  {cell}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function QuestionMedia({ question }) {
  const { t } = useTranslation();
  if (!question.image && !question.table && !question.code) return null;

  return (
    <div className="exam-media">
      {question.image && <QuestionImage mediaId={question.image} alt={t("community.exams.media.imageAlt")} />}
      {question.table && <QuestionTable table={question.table} />}
      {question.code && (
        <pre className="exam-media__code" dir="ltr">
          <code>{question.code}</code>
        </pre>
      )}
    </div>
  );
}

/**
 * سؤال واحد يدعم:
 * - MultipleChoice / TrueFalse (اختيار واحد)
 * - MultipleSelect (اختيار متعدد)
 * - ShortAnswer (إجابة قصيرة)
 */
function ExamQuestion({
  question,
  index,
  chosen,
  onChoose,
  isReview,
  correctAnswersVisible = true,
  domId,
}) {
  const { t, i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const type = question.type || "MultipleChoice";
  const points = Number(question.points ?? 1);

  const isMultipleSelect = type === "MultipleSelect";
  const isShortAnswer = type === "ShortAnswer";

  const selectedIds = isMultipleSelect
    ? Array.isArray(chosen)
      ? chosen
      : Array.isArray(question.selectedOptionIds)
        ? question.selectedOptionIds
        : []
    : [];

  const textValue = isShortAnswer
    ? typeof chosen === "string"
      ? chosen
      : question.textAnswer ?? ""
    : "";

  const hasAnswered = isMultipleSelect
    ? selectedIds.length > 0
    : isShortAnswer
      ? Boolean(String(textValue).trim())
      : chosen !== null && chosen !== undefined;

  const isRight =
    typeof question.isCorrect === "boolean"
      ? question.isCorrect
      : isMultipleSelect
        ? Array.isArray(question.correctAnswers) &&
          selectedIds.length === question.correctAnswers.length &&
          selectedIds.every((id) => question.correctAnswers.includes(id))
        : isShortAnswer
          ? Boolean(
              String(textValue).trim() &&
                (question.acceptedAnswers ?? []).some((ans) =>
                  question.isCaseSensitive
                    ? ans === String(textValue).trim()
                    : ans.toLowerCase() === String(textValue).trim().toLowerCase(),
                ),
            )
          : chosen === question.answer;

  const showReviewState = isReview && correctAnswersVisible;

  function toggleMultiSelectOption(optionId) {
    if (isReview || !onChoose) return;
    const exists = selectedIds.includes(optionId);
    const next = exists ? selectedIds.filter((id) => id !== optionId) : [...selectedIds, optionId];
    onChoose(next);
  }

  return (
    <div
      id={domId}
      className={`exam-question ${showReviewState ? (isRight ? "is-right" : "is-wrong") : ""}`}
      role={isShortAnswer || isMultipleSelect ? "group" : "radiogroup"}
      aria-labelledby={`question-${question.id}-title`}
    >
      <div id={`question-${question.id}-title`} className="exam-question__title" style={{ justifyContent: "space-between" }}>
        <div style={{ display: "flex", alignItems: "baseline", gap: "8px", flexWrap: "wrap" }}>
          <span className="exam-question__number">{t("community.exams.questionNumber", { number: index + 1 })}</span>
          <span dir="auto">{question.text}</span>
        </div>
        <span className="exam-question__points">
          {showReviewState
            ? `${Number(question.earnedPoints ?? (isRight ? points : 0))} / ${points}`
            : t("community.exams.pointsLabel", { count: points })}
        </span>
      </div>

      <QuestionMedia question={question} />

      {isShortAnswer ? (
        <div className="exam-question__short">
          <input
            type="text"
            className="exam-short-input"
            dir="auto"
            value={textValue}
            disabled={isReview}
            maxLength={1000}
            placeholder={t("community.exams.shortAnswerPlaceholder")}
            onChange={(event) => onChoose?.(event.target.value)}
          />
          {showReviewState && Array.isArray(question.acceptedAnswers) && question.acceptedAnswers.length > 0 && (
            <p className="exam-question__accepted">
              <strong>{t("community.exams.acceptedAnswersLabel")}: </strong>
              <span dir="auto">{question.acceptedAnswers.join(" · ")}</span>
            </p>
          )}
        </div>
      ) : (
        <div className="exam-question__options">
          {(question.options ?? []).map((option, optionIndex) => {
            const isStringOption = typeof option === "string";
            const optionId = isStringOption ? optionIndex : option.id;
            const optionText = isStringOption ? option : option.text;

            const isChosen = isMultipleSelect ? selectedIds.includes(optionId) : chosen === optionId;

            const isAnswer = showReviewState
              ? isStringOption
                ? isMultipleSelect
                  ? Array.isArray(question.answer) && question.answer.includes(optionIndex)
                  : question.answer === optionIndex
                : isMultipleSelect
                  ? (question.correctOptionIds ?? []).includes(optionId)
                  : question.correctOptionId === optionId ||
                    (question.correctOptionIds ?? []).includes(optionId)
              : false;

            let state = isChosen ? "is-chosen" : "";
            if (showReviewState && isAnswer) state = "is-answer";
            else if (showReviewState && isChosen) state = "is-mistake";

            return (
              <label key={optionId ?? optionIndex} className={`exam-option ${state}`}>
                <input
                  type={isMultipleSelect ? "checkbox" : "radio"}
                  name={`question-${question.id}`}
                  checked={isChosen}
                  disabled={isReview}
                  onChange={() => (isMultipleSelect ? toggleMultiSelectOption(optionId) : onChoose?.(optionId))}
                />
                <span className="exam-circle" aria-hidden="true">
                  {showReviewState && isAnswer ? (
                    <Icon name="check" size={16} strokeWidth={3} />
                  ) : showReviewState && isChosen ? (
                    <Icon name="x" size={16} strokeWidth={3} />
                  ) : (
                    optionLetter(optionIndex, language)
                  )}
                </span>
                <span dir="auto">{optionText}</span>
              </label>
            );
          })}
        </div>
      )}

      {isReview && !hasAnswered && (
        <p className="exam-question__note">{t("community.exams.unanswered")}</p>
      )}

      {showReviewState && question.explanation && (
        <div className="exam-question__explanation">
          <strong>{t("community.exams.explanation")}</strong>
          <p dir="auto">{question.explanation}</p>
        </div>
      )}
    </div>
  );
}

export default ExamQuestion;
