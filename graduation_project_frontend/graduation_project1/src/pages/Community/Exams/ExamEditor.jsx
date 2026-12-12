import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useOutletContext, useParams } from "react-router";
import Icon from "../../../components/Icon/Icon.jsx";
import StudyHeader from "../../Study/StudyHeader/StudyHeader.jsx";
import EmptyState from "../../Study/EmptyState/EmptyState.jsx";
import { PostOrigin } from "../CommunityPostCard/CommunityPostCard.jsx";
import ExamQuestion from "./ExamQuestion.jsx";
import { GENERAL_ID, findCommunity, localName } from "../../../data/communities.js";
import { useServerCommunities } from "../../../hooks/useServerCommunities.js";
import { useAuth } from "../../../hooks/useAuth.js";
import { getCoursesRequest } from "../../../api/courses.js";
import { buildMediaContentPath, uploadMediaRequest } from "../../../api/media.js";
import { extractExamError, translateExamMessage } from "../../../api/examErrors.js";
import { useMediaUrl } from "../../../hooks/useMediaUrl.js";
import { CREATE_EXAM_PATH, examPath, optionLetter } from "./examUtils.js";
import "../../Study/Search/Search.css";
import "./Exams.css";
import "./ExamEditor.css";

const MAX_QUESTIONS = 100;
const MIN_OPTIONS = 2;
const MAX_MC_OPTIONS = 5;
const MAX_MS_OPTIONS = 6;
const MAX_TITLE_LENGTH = 80;
const DURATIONS = [3, 5, 10, 15, 20, 30, 45, 60, 90, 120];
const MAX_IMAGE_SIZE = 5 * 1024 * 1024;
const TABLE_LIMITS = { rows: 10, cols: 6 };
const DRAFT_KEY = "areatk-community-exam-draft-v2";

const QUESTION_TYPES = ["MultipleChoice", "MultipleSelect", "TrueFalse", "ShortAnswer"];

const newQuestion = (type = "MultipleChoice", trueLabel = "True", falseLabel = "False") => ({
  id: crypto.randomUUID(),
  type,
  points: 1,
  text: "",
  options:
    type === "TrueFalse"
      ? [trueLabel, falseLabel]
      : type === "ShortAnswer"
        ? []
        : ["", ""],
  answer: type === "MultipleChoice" || type === "TrueFalse" ? null : null,
  correctAnswers: [],
  acceptedAnswers: type === "ShortAnswer" ? [""] : [],
  isCaseSensitive: false,
  imageMediaId: null,
  image: null,
  table: null,
  code: null,
  explanation: null,
});

const newTable = () => ({ hasHeader: true, rows: Array.from({ length: 3 }, () => ["", "", ""]) });

function toLocalDateTimeInput(utcIso) {
  if (!utcIso) return "";
  const date = new Date(utcIso);
  if (Number.isNaN(date.getTime())) return "";
  const offsetMs = date.getTimezoneOffset() * 60 * 1000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

function toUtcIsoFromLocal(localValue) {
  if (!localValue || !String(localValue).trim()) return null;
  const date = new Date(localValue);
  if (Number.isNaN(date.getTime())) return null;
  return date.toISOString();
}

function toEditable(question) {
  const type = QUESTION_TYPES.includes(question.type) ? question.type : "MultipleChoice";
  const rawOptions = Array.isArray(question.options) ? question.options : [];
  const optionTexts = rawOptions.map((o) => (typeof o === "string" ? o : o.text ?? ""));

  let answer = null;
  let correctAnswers = [];

  if (rawOptions.length > 0 && typeof rawOptions[0] === "object") {
    const correctIndices = rawOptions
      .map((o, idx) => (o.isCorrect || (question.correctOptionId && o.id === question.correctOptionId) ? idx : -1))
      .filter((idx) => idx !== -1);

    if (type === "MultipleSelect") {
      correctAnswers = correctIndices;
    } else {
      answer = correctIndices[0] ?? null;
    }
  } else {
    answer = typeof question.answer === "number" ? question.answer : null;
    correctAnswers = Array.isArray(question.correctAnswers) ? question.correctAnswers : [];
  }

  return {
    id: question.id || crypto.randomUUID(),
    type,
    points: Math.max(1, Number(question.points ?? 1)),
    text: question.text ?? "",
    options: optionTexts,
    answer,
    correctAnswers,
    acceptedAnswers:
      type === "ShortAnswer"
        ? Array.isArray(question.acceptedAnswers) && question.acceptedAnswers.length > 0
          ? [...question.acceptedAnswers]
          : [""]
        : [],
    isCaseSensitive: Boolean(question.isCaseSensitive),
    imageMediaId: question.imageMediaId ?? null,
    image: question.imageMediaId ? buildMediaContentPath(question.imageMediaId) : question.image ?? null,
    table: question.table
      ? { ...question.table, rows: question.table.rows.map((row) => [...row]) }
      : null,
    code: question.code ?? null,
    explanation: question.explanation ?? null,
  };
}

function loadDraft() {
  try {
    return JSON.parse(localStorage.getItem(DRAFT_KEY));
  } catch {
    return null;
  }
}

function issuesOf(question) {
  const issues = [];
  if (!String(question.text ?? "").trim()) issues.push("text");
  if (!Number.isInteger(Number(question.points)) || Number(question.points) < 1) {
    issues.push("points");
  }

  if (question.type === "ShortAnswer") {
    const validAnswers = (question.acceptedAnswers ?? []).filter((a) => String(a ?? "").trim());
    if (validAnswers.length === 0) issues.push("answer");
  } else if (question.type === "MultipleSelect") {
    if ((question.options ?? []).length < 2 || question.options.some((o) => !String(o ?? "").trim())) {
      issues.push("options");
    }
    if (!Array.isArray(question.correctAnswers) || question.correctAnswers.length === 0) {
      issues.push("answer");
    }
  } else {
    if ((question.options ?? []).length < 2 || question.options.some((o) => !String(o ?? "").trim())) {
      issues.push("options");
    }
    if (question.answer === null || question.answer === undefined) {
      issues.push("answer");
    }
  }

  return issues;
}

function cleanTable(table) {
  if (!table) return null;
  const rows = table.rows.map((row) => row.map((cell) => cell.trim()));
  if (rows.every((row) => row.every((cell) => !cell))) return null;

  let lastRow = rows.length - 1;
  while (lastRow > 0 && rows[lastRow].every((cell) => !cell)) lastRow -= 1;

  let lastCol = rows[0].length - 1;
  while (lastCol > 0 && rows.slice(0, lastRow + 1).every((row) => !row[lastCol])) lastCol -= 1;

  return {
    hasHeader: table.hasHeader,
    rows: rows.slice(0, lastRow + 1).map((row) => row.slice(0, lastCol + 1)),
  };
}

function toPreviewQuestion(question) {
  const table = cleanTable(question.table);
  const options = (question.options ?? []).map((optText, idx) => ({
    id: `preview-opt-${idx}`,
    displayOrder: idx + 1,
    text: String(optText ?? "").trim(),
  }));

  const correctOptionId =
    (question.type === "MultipleChoice" || question.type === "TrueFalse") &&
    typeof question.answer === "number" &&
    options[question.answer]
      ? options[question.answer].id
      : null;

  const correctOptionIds =
    question.type === "MultipleSelect"
      ? (question.correctAnswers ?? [])
          .map((idx) => options[idx]?.id)
          .filter(Boolean)
      : correctOptionId
        ? [correctOptionId]
        : [];

  return {
    id: question.id,
    type: question.type,
    points: Math.max(1, Number(question.points ?? 1)),
    text: String(question.text ?? "").trim(),
    options,
    answer: question.answer,
    correctOptionId,
    correctOptionIds,
    acceptedAnswers: (question.acceptedAnswers ?? []).map((a) => String(a ?? "").trim()).filter(Boolean),
    isCaseSensitive: Boolean(question.isCaseSensitive),
    image: question.image || (question.imageMediaId ? buildMediaContentPath(question.imageMediaId) : null),
    table,
    code: question.code?.trim() ? question.code : null,
    explanation: question.explanation?.trim() ? question.explanation.trim() : null,
  };
}

function toBackendQuestionPayload(question, index) {
  const table = cleanTable(question.table);
  const base = {
    type: question.type,
    points: Math.max(1, Number(question.points ?? 1)),
    displayOrder: index + 1,
    text: String(question.text ?? "").trim(),
    imageMediaId: question.imageMediaId || null,
    tableJson: table ? JSON.stringify(table) : null,
    code: question.code?.trim() ? question.code : null,
    explanation: question.explanation?.trim() ? question.explanation.trim() : null,
    isCaseSensitive: Boolean(question.isCaseSensitive),
  };

  if (question.type === "ShortAnswer") {
    return {
      ...base,
      options: null,
      acceptedAnswers: (question.acceptedAnswers ?? [])
        .map((a) => String(a ?? "").trim())
        .filter(Boolean),
    };
  }

  return {
    ...base,
    acceptedAnswers: null,
    options: (question.options ?? []).map((optText, idx) => ({
      text: String(optText ?? "").trim(),
      isCorrect:
        question.type === "MultipleSelect"
          ? (question.correctAnswers ?? []).includes(idx)
          : question.answer === idx,
    })),
  };
}

function ImageField({ mediaSource, onReplace, onRemove }) {
  const { t } = useTranslation();
  const { url } = useMediaUrl(mediaSource);

  return (
    <div className="builder-block builder-image">
      {url ? <img src={url} alt={t("community.exams.media.imageAlt")} /> : <div className="builder-image__loading" />}
      <div className="builder-block__tools">
        <button type="button" className="builder-chip" onClick={onReplace}>
          <Icon name="upload" size={15} />
          {t("community.exams.builder.image.replace")}
        </button>
        <button type="button" className="builder-chip builder-chip--danger" onClick={onRemove}>
          <Icon name="trash" size={15} />
          {t("community.exams.builder.image.remove")}
        </button>
      </div>
    </div>
  );
}

function TableEditor({ table, onChange, onRemove }) {
  const { t } = useTranslation();
  const rowCount = table.rows.length;
  const colCount = table.rows[0].length;

  function setCell(rowIndex, colIndex, value) {
    onChange({
      ...table,
      rows: table.rows.map((row, r) => (r === rowIndex ? row.map((cell, c) => (c === colIndex ? value : cell)) : row)),
    });
  }

  const addRow = () => onChange({ ...table, rows: [...table.rows, Array(colCount).fill("")] });
  const removeRow = () => onChange({ ...table, rows: table.rows.slice(0, -1) });
  const addCol = () => onChange({ ...table, rows: table.rows.map((row) => [...row, ""]) });
  const removeCol = () => onChange({ ...table, rows: table.rows.map((row) => row.slice(0, -1)) });

  return (
    <div className="builder-block">
      <div className="builder-block__head">
        <Icon name="table" size={16} />
        <strong>{t("community.exams.builder.table.title")}</strong>
        <button
          type="button"
          className="exam-icon-button builder-block__remove"
          aria-label={t("community.exams.builder.table.remove")}
          title={t("community.exams.builder.table.remove")}
          onClick={onRemove}
        >
          <Icon name="x" size={16} />
        </button>
      </div>

      <div className="builder-table" style={{ "--cols": colCount }}>
        {table.rows.map((row, rowIndex) =>
          row.map((cell, colIndex) => (
            <input
              key={`${rowIndex}-${colIndex}`}
              dir="auto"
              value={cell}
              maxLength={80}
              className={table.hasHeader && rowIndex === 0 ? "is-head" : ""}
              aria-label={t("community.exams.builder.table.cell", { row: rowIndex + 1, col: colIndex + 1 })}
              onChange={(event) => setCell(rowIndex, colIndex, event.target.value)}
            />
          ))
        )}
      </div>

      <div className="builder-block__tools">
        <button type="button" className="builder-chip" disabled={rowCount >= TABLE_LIMITS.rows} onClick={addRow}>
          <Icon name="plus" size={14} strokeWidth={2.5} />
          {t("community.exams.builder.table.addRow")}
        </button>
        <button type="button" className="builder-chip" disabled={rowCount <= 1} onClick={removeRow}>
          <Icon name="x" size={14} strokeWidth={2.5} />
          {t("community.exams.builder.table.removeRow")}
        </button>
        <button type="button" className="builder-chip" disabled={colCount >= TABLE_LIMITS.cols} onClick={addCol}>
          <Icon name="plus" size={14} strokeWidth={2.5} />
          {t("community.exams.builder.table.addCol")}
        </button>
        <button type="button" className="builder-chip" disabled={colCount <= 1} onClick={removeCol}>
          <Icon name="x" size={14} strokeWidth={2.5} />
          {t("community.exams.builder.table.removeCol")}
        </button>
        <label className="builder-check">
          <input
            type="checkbox"
            checked={table.hasHeader}
            onChange={(event) => onChange({ ...table, hasHeader: event.target.checked })}
          />
          {t("community.exams.builder.table.header")}
        </label>
      </div>
    </div>
  );
}

function CodeEditor({ value, onChange, onRemove }) {
  const { t } = useTranslation();

  function handleKeyDown(event) {
    if (event.key !== "Tab" || event.shiftKey) return;
    event.preventDefault();
    const { selectionStart, selectionEnd } = event.target;
    const next = `${value.slice(0, selectionStart)}  ${value.slice(selectionEnd)}`;
    onChange(next);
    requestAnimationFrame(() => event.target.setSelectionRange(selectionStart + 2, selectionStart + 2));
  }

  return (
    <div className="builder-block">
      <div className="builder-block__head">
        <Icon name="code" size={16} />
        <strong>{t("community.exams.builder.code.title")}</strong>
        <button
          type="button"
          className="exam-icon-button builder-block__remove"
          aria-label={t("community.exams.builder.code.remove")}
          title={t("community.exams.builder.code.remove")}
          onClick={onRemove}
        >
          <Icon name="x" size={16} />
        </button>
      </div>
      <textarea
        className="builder-code"
        dir="ltr"
        spellCheck={false}
        rows={5}
        maxLength={3000}
        value={value}
        placeholder={t("community.exams.builder.code.placeholder")}
        aria-label={t("community.exams.builder.code.title")}
        onChange={(event) => onChange(event.target.value)}
        onKeyDown={handleKeyDown}
      />
    </div>
  );
}

function QuestionCard({ question, index, total, showIssues, token, cardRef, onChange, onMove, onDuplicate, onRemove }) {
  const { t, i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const fileRef = useRef(null);
  const [imageError, setImageError] = useState(null);
  const [isUploading, setIsUploading] = useState(false);

  const issues = issuesOf(question);
  const isReady = issues.length === 0;
  const number = index + 1;
  const maxOptions = question.type === "MultipleSelect" ? MAX_MS_OPTIONS : MAX_MC_OPTIONS;

  function handleTypeChange(nextType) {
    if (nextType === question.type) return;
    if (nextType === "ShortAnswer") {
      onChange({
        type: nextType,
        options: [],
        answer: null,
        correctAnswers: [],
        acceptedAnswers: question.acceptedAnswers?.length ? question.acceptedAnswers : [""],
      });
      return;
    }

    if (nextType === "TrueFalse") {
      onChange({
        type: nextType,
        options: [t("community.exams.builder.trueLabel"), t("community.exams.builder.falseLabel")],
        answer: 0,
        correctAnswers: [],
        acceptedAnswers: [],
      });
      return;
    }

    const baseOpts =
      question.options?.length >= 2
        ? question.options.slice(0, nextType === "MultipleSelect" ? MAX_MS_OPTIONS : MAX_MC_OPTIONS)
        : ["", ""];

    onChange({
      type: nextType,
      options: baseOpts,
      answer: nextType === "MultipleChoice" ? (typeof question.answer === "number" ? question.answer : 0) : null,
      correctAnswers:
        nextType === "MultipleSelect"
          ? typeof question.answer === "number"
            ? [question.answer]
            : question.correctAnswers?.length
              ? question.correctAnswers
              : [0]
          : [],
      acceptedAnswers: [],
    });
  }

  function setOption(optionIndex, value) {
    onChange({ options: question.options.map((option, i) => (i === optionIndex ? value : option)) });
  }

  function toggleCorrectMulti(optionIndex) {
    const current = Array.isArray(question.correctAnswers) ? question.correctAnswers : [];
    const next = current.includes(optionIndex)
      ? current.filter((i) => i !== optionIndex)
      : [...current, optionIndex].sort((a, b) => a - b);
    onChange({ correctAnswers: next });
  }

  function removeOption(optionIndex) {
    let answer = question.answer;
    if (answer === optionIndex) answer = null;
    else if (answer !== null && answer > optionIndex) answer -= 1;

    const correctAnswers = (question.correctAnswers ?? [])
      .filter((i) => i !== optionIndex)
      .map((i) => (i > optionIndex ? i - 1 : i));

    onChange({ options: question.options.filter((_, i) => i !== optionIndex), answer, correctAnswers });
  }

  function setAcceptedAnswer(ansIndex, value) {
    onChange({
      acceptedAnswers: (question.acceptedAnswers ?? []).map((item, idx) => (idx === ansIndex ? value : item)),
    });
  }

  async function handleImage(event) {
    const file = event.target.files[0];
    event.target.value = "";
    if (!file) return;

    if (!file.type.startsWith("image/")) {
      setImageError(t("community.exams.builder.image.notImage"));
      return;
    }
    if (file.size > MAX_IMAGE_SIZE) {
      setImageError(t("community.exams.builder.image.tooBig"));
      return;
    }

    setImageError(null);
    setIsUploading(true);
    try {
      const uploaded = await uploadMediaRequest(
        { file, purpose: "ExamQuestionImage" },
        { token },
      );
      const mediaId = uploaded?.id ?? null;
      if (!mediaId) throw new Error("Missing media ID");
      onChange({
        imageMediaId: mediaId,
        image: buildMediaContentPath(mediaId),
      });
    } catch {
      setImageError(t("community.exams.builder.image.failed"));
    } finally {
      setIsUploading(false);
    }
  }

  const attachments = [
    { id: "image", icon: "image", isAdded: Boolean(question.imageMediaId || question.image), add: () => fileRef.current.click() },
    { id: "table", icon: "table", isAdded: question.table !== null, add: () => onChange({ table: newTable() }) },
    { id: "code", icon: "code", isAdded: question.code !== null, add: () => onChange({ code: "" }) },
    { id: "explanation", icon: "feather", isAdded: question.explanation !== null, add: () => onChange({ explanation: "" }) },
  ].filter((item) => !item.isAdded);

  return (
    <section
      ref={cardRef}
      className={`builder-question ${showIssues && !isReady ? "is-invalid" : ""}`}
      aria-labelledby={`builder-q-${question.id}`}
    >
      <header className="builder-question__head">
        <span className={`builder-question__number ${isReady ? "is-ready" : ""}`} aria-hidden="true">
          {isReady ? <Icon name="check" size={16} strokeWidth={3} /> : number}
        </span>
        <h3 id={`builder-q-${question.id}`}>{t("community.exams.questionNumber", { number })}</h3>
        <span className={`builder-status ${isReady ? "is-ready" : ""}`}>
          {t(`community.exams.builder.status.${isReady ? "ready" : "incomplete"}`)}
        </span>

        <div className="builder-question__tools">
          <button
            type="button"
            className="exam-icon-button"
            disabled={index === 0}
            aria-label={t("community.exams.builder.moveUp")}
            title={t("community.exams.builder.moveUp")}
            onClick={() => onMove(-1)}
          >
            <Icon name="arrowUp" size={16} />
          </button>
          <button
            type="button"
            className="exam-icon-button"
            disabled={index === total - 1}
            aria-label={t("community.exams.builder.moveDown")}
            title={t("community.exams.builder.moveDown")}
            onClick={() => onMove(1)}
          >
            <Icon name="arrowDown" size={16} />
          </button>
          <button
            type="button"
            className="exam-icon-button"
            disabled={total >= MAX_QUESTIONS}
            aria-label={t("community.exams.builder.duplicate")}
            title={t("community.exams.builder.duplicate")}
            onClick={onDuplicate}
          >
            <Icon name="copy" size={16} />
          </button>
          {total > 1 && (
            <button
              type="button"
              className="exam-icon-button builder-question__delete"
              aria-label={t("community.exams.form.removeQuestion", { number })}
              title={t("community.exams.form.removeQuestion", { number })}
              onClick={onRemove}
            >
              <Icon name="trash" size={16} />
            </button>
          )}
        </div>
      </header>

      {/* نوع السؤال والنقاط */}
      <div className="builder-question__meta">
        <label className="exam-field exam-field--inline">
          <span>{t("community.exams.builder.questionType")}</span>
          <select value={question.type} onChange={(e) => handleTypeChange(e.target.value)}>
            {QUESTION_TYPES.map((typeOption) => (
              <option key={typeOption} value={typeOption}>
                {t(`community.exams.types.${typeOption}`)}
              </option>
            ))}
          </select>
        </label>

        <label className="exam-field exam-field--inline">
          <span>{t("community.exams.builder.points")}</span>
          <input
            type="number"
            min={1}
            max={100}
            value={question.points}
            onChange={(e) => onChange({ points: Math.max(1, Math.min(100, Number(e.target.value) || 1)) })}
          />
        </label>
      </div>

      <textarea
        className="builder-question__text"
        data-question-text
        dir="auto"
        rows={2}
        maxLength={600}
        value={question.text}
        placeholder={t("community.exams.form.questionPlaceholder")}
        aria-label={t("community.exams.questionNumber", { number })}
        aria-invalid={showIssues && issues.includes("text")}
        onChange={(event) => onChange({ text: event.target.value })}
      />

      {isUploading && <div className="builder-block builder-image__loading">{t("community.exams.builder.image.uploading")}</div>}
      {(question.image || question.imageMediaId) && !isUploading && (
        <ImageField
          mediaSource={question.image || buildMediaContentPath(question.imageMediaId)}
          onReplace={() => fileRef.current.click()}
          onRemove={() => onChange({ image: null, imageMediaId: null })}
        />
      )}
      {question.table && (
        <TableEditor table={question.table} onChange={(table) => onChange({ table })} onRemove={() => onChange({ table: null })} />
      )}
      {question.code !== null && (
        <CodeEditor value={question.code} onChange={(code) => onChange({ code })} onRemove={() => onChange({ code: null })} />
      )}
      {imageError && (
        <p className="builder-inline-error" role="alert">
          {imageError}
        </p>
      )}

      {attachments.length > 0 && (
        <div className="builder-attach">
          <span>{t("community.exams.builder.attach")}</span>
          {attachments.map((item) => (
            <button key={item.id} type="button" className="builder-chip" onClick={item.add}>
              <Icon name={item.icon} size={15} />
              {t(`community.exams.builder.attachments.${item.id}`)}
            </button>
          ))}
        </div>
      )}
      <input ref={fileRef} type="file" accept="image/*" hidden onChange={handleImage} />

      {question.type === "ShortAnswer" ? (
        <div className="builder-options">
          <div className="builder-options__head">
            <strong>{t("community.exams.builder.shortAnswersTitle")}</strong>
            <span>{t("community.exams.builder.shortAnswersHint")}</span>
          </div>
          <ol className="exam-editor__options">
            {(question.acceptedAnswers ?? []).map((ans, ansIndex) => (
              <li key={ansIndex} className="exam-editor__option is-correct">
                <span className="exam-circle" aria-hidden="true">
                  <Icon name="check" size={15} strokeWidth={3} />
                </span>
                <input
                  dir="auto"
                  value={ans}
                  maxLength={200}
                  placeholder={t("community.exams.builder.shortAnswerPlaceholder")}
                  aria-invalid={showIssues && issues.includes("answer") && !String(ans ?? "").trim()}
                  onChange={(e) => setAcceptedAnswer(ansIndex, e.target.value)}
                />
                {(question.acceptedAnswers ?? []).length > 1 && (
                  <button
                    type="button"
                    className="exam-icon-button"
                    aria-label={t("community.exams.form.removeOption")}
                    onClick={() =>
                      onChange({
                        acceptedAnswers: question.acceptedAnswers.filter((_, i) => i !== ansIndex),
                      })
                    }
                  >
                    <Icon name="x" size={16} />
                  </button>
                )}
              </li>
            ))}
          </ol>
          <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: "12px", flexWrap: "wrap" }}>
            {(question.acceptedAnswers ?? []).length < 10 && (
              <button
                type="button"
                className="exam-add"
                onClick={() => onChange({ acceptedAnswers: [...(question.acceptedAnswers ?? []), ""] })}
              >
                <Icon name="plus" size={15} strokeWidth={2.5} />
                {t("community.exams.builder.addAcceptedAnswer")}
              </button>
            )}
            <label className="builder-check">
              <input
                type="checkbox"
                checked={Boolean(question.isCaseSensitive)}
                onChange={(e) => onChange({ isCaseSensitive: e.target.checked })}
              />
              {t("community.exams.builder.caseSensitive")}
            </label>
          </div>
        </div>
      ) : (
        <div className="builder-options">
          <div className="builder-options__head">
            <strong>{t("community.exams.builder.options")}</strong>
            <span>
              {t(
                question.type === "MultipleSelect"
                  ? "community.exams.builder.optionsHintMulti"
                  : "community.exams.builder.optionsHint",
              )}
            </span>
          </div>

          <ol
            className="exam-editor__options"
            role={question.type === "MultipleSelect" ? "group" : "radiogroup"}
            aria-label={t("community.exams.form.correct")}
          >
            {question.options.map((option, optionIndex) => {
              const isCorrect =
                question.type === "MultipleSelect"
                  ? (question.correctAnswers ?? []).includes(optionIndex)
                  : question.answer === optionIndex;
              const letter = optionLetter(optionIndex, language);

              return (
                <li key={optionIndex} className={`exam-editor__option ${isCorrect ? "is-correct" : ""}`}>
                  <button
                    type="button"
                    role={question.type === "MultipleSelect" ? "checkbox" : "radio"}
                    aria-checked={isCorrect}
                    className="exam-circle"
                    aria-label={t("community.exams.form.markCorrect", { letter })}
                    title={t("community.exams.form.markCorrect", { letter })}
                    onClick={() =>
                      question.type === "MultipleSelect"
                        ? toggleCorrectMulti(optionIndex)
                        : onChange({ answer: optionIndex })
                    }
                  >
                    {isCorrect ? <Icon name="check" size={16} strokeWidth={3} /> : letter}
                  </button>

                  <input
                    dir="auto"
                    value={option}
                    maxLength={200}
                    placeholder={t("community.exams.form.optionPlaceholder", { letter })}
                    aria-invalid={showIssues && !String(option ?? "").trim()}
                    onChange={(event) => setOption(optionIndex, event.target.value)}
                  />

                  {question.type !== "TrueFalse" && question.options.length > MIN_OPTIONS && (
                    <button
                      type="button"
                      className="exam-icon-button"
                      aria-label={t("community.exams.form.removeOption")}
                      title={t("community.exams.form.removeOption")}
                      onClick={() => removeOption(optionIndex)}
                    >
                      <Icon name="x" size={16} />
                    </button>
                  )}
                </li>
              );
            })}
          </ol>

          {question.type !== "TrueFalse" && question.options.length < maxOptions && (
            <button type="button" className="exam-add" onClick={() => onChange({ options: [...question.options, ""] })}>
              <Icon name="plus" size={15} strokeWidth={2.5} />
              {t("community.exams.form.addOption")}
            </button>
          )}
        </div>
      )}

      {question.explanation !== null && (
        <div className="builder-block">
          <div className="builder-block__head">
            <Icon name="feather" size={16} />
            <strong>{t("community.exams.explanation")}</strong>
            <button
              type="button"
              className="exam-icon-button builder-block__remove"
              aria-label={t("community.exams.builder.explanationRemove")}
              title={t("community.exams.builder.explanationRemove")}
              onClick={() => onChange({ explanation: null })}
            >
              <Icon name="x" size={16} />
            </button>
          </div>
          <textarea
            className="builder-question__text builder-question__text--small"
            dir="auto"
            rows={2}
            maxLength={600}
            value={question.explanation}
            placeholder={t("community.exams.builder.explanationPlaceholder")}
            aria-label={t("community.exams.explanation")}
            onChange={(event) => onChange({ explanation: event.target.value })}
          />
        </div>
      )}

      {showIssues && !isReady && (
        <ul className="builder-question__issues" role="alert">
          {issues.map((issue) => (
            <li key={issue}>{t(`community.exams.builder.issues.${issue}`)}</li>
          ))}
        </ul>
      )}
    </section>
  );
}

function BuilderPreview({ title, description, communityId, branchId, duration, questions }) {
  const { t } = useTranslation();
  const [answers, setAnswers] = useState({});
  const [showAnswers, setShowAnswers] = useState(false);
  const serverCommunities = useServerCommunities();
  const community = serverCommunities.findCommunity(communityId) ?? findCommunity(communityId);
  const shown = questions.map(toPreviewQuestion);
  const totalPoints = shown.reduce((sum, q) => sum + Number(q.points ?? 1), 0);

  return (
    <div className="builder-preview">
      <p className="builder-preview__banner">
        <Icon name="eye" size={18} />
        <span>{t("community.exams.builder.preview.banner")}</span>
        <button type="button" className="builder-chip" onClick={() => setShowAnswers((current) => !current)}>
          <Icon name={showAnswers ? "eyeOff" : "check"} size={15} />
          {t(`community.exams.builder.preview.${showAnswers ? "hideAnswers" : "showAnswers"}`)}
        </button>
      </p>

      <section className="exam-intro" style={{ "--track": community?.color }}>
        <PostOrigin
          post={{
            communityId,
            branchId: branchId || null,
            communityNameAr: community?.nameAr,
            communityNameEn: community?.nameEn,
          }}
        />
        <h2 className="exam-intro__title" dir="auto">
          {title.trim() || t("community.exams.builder.untitled")}
        </h2>
        {description.trim() && (
          <p className="exam-intro__description" dir="auto">
            {description}
          </p>
        )}
        <div className="exam-intro__meta">
          <span>
            <Icon name="checkSquare" size={14} />
            {t("community.exams.questionsCount", { count: questions.length })}
          </span>
          <span>
            <Icon name="clock" size={14} />
            {t("community.exams.minutes", { count: duration })}
          </span>
          <span>{t("community.exams.pointsLabel", { count: totalPoints })}</span>
        </div>
      </section>

      <div className="exam-questions">
        {shown.map((question, index) => (
          <ExamQuestion
            key={question.id}
            question={question}
            index={index}
            chosen={answers[question.id] ?? null}
            onChoose={(value) => setAnswers((current) => ({ ...current, [question.id]: value }))}
            isReview={showAnswers}
            correctAnswersVisible={showAnswers}
          />
        ))}
      </div>
    </div>
  );
}

function ExamEditor({ editing }) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { exams, memberships } = useOutletContext();
  const { token } = useAuth();
  const serverCommunities = useServerCommunities();
  const language = i18n.resolvedLanguage;

  const allCommunities =
    serverCommunities.communities.length > 0
      ? serverCommunities.communities
      : memberships.myCommunities.length > 0
        ? memberships.myCommunities
        : [findCommunity(GENERAL_ID)];

  const defaultCommunityId = allCommunities[0]?.id ?? GENERAL_ID;

  const [exam, setExam] = useState(() => {
    if (editing) {
      return {
        title: editing.title ?? "",
        description: editing.description ?? "",
        communityId: editing.communityId ?? defaultCommunityId,
        branchId: editing.branchId ?? "",
        courseId: editing.courseId ?? "",
        duration: editing.durationMinutes ?? editing.duration ?? 15,
        passingScore: editing.passingScore ?? "",
        maxAttempts: editing.maxAttempts ?? "",
        startsAtLocal: toLocalDateTimeInput(editing.startsAtUtc),
        endsAtLocal: toLocalDateTimeInput(editing.endsAtUtc),
        showResultsImmediately: editing.showResultsImmediately !== false,
        showCorrectAnswers: editing.showCorrectAnswers !== false,
        questions: editing.questions?.length ? editing.questions.map(toEditable) : [newQuestion()],
      };
    }

    const draft = loadDraft();
    const isValidDraft = draft && Array.isArray(draft.questions) && draft.questions.length > 0;
    const blank = {
      title: "",
      description: "",
      communityId: defaultCommunityId,
      branchId: "",
      courseId: "",
      duration: 15,
      passingScore: "",
      maxAttempts: "",
      startsAtLocal: "",
      endsAtLocal: "",
      showResultsImmediately: true,
      showCorrectAnswers: true,
      questions: [newQuestion()],
    };
    if (!isValidDraft) return blank;

    const hasPlace = allCommunities.some((place) => place.id === draft.communityId);
    return {
      ...blank,
      ...draft,
      communityId: hasPlace ? draft.communityId : defaultCommunityId,
      branchId: hasPlace ? draft.branchId ?? "" : "",
      courseId: hasPlace ? draft.courseId ?? "" : "",
      questions: draft.questions.map(toEditable),
    };
  });

  const {
    title,
    description,
    communityId,
    branchId,
    courseId,
    duration,
    passingScore,
    maxAttempts,
    startsAtLocal,
    endsAtLocal,
    showResultsImmediately,
    showCorrectAnswers,
    questions,
  } = exam;

  const [courses, setCourses] = useState([]);
  const [view, setView] = useState("edit");
  const [showIssues, setShowIssues] = useState(false);
  const [error, setError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);
  const [isConfirmingDiscard, setIsConfirmingDiscard] = useState(false);
  const [scrollTarget, setScrollTarget] = useState(null);
  const cardRefs = useRef({});
  const titleRef = useRef(null);

  useEffect(() => {
    if (editing) return;
    try {
      localStorage.setItem(DRAFT_KEY, JSON.stringify(exam));
    } catch {
      // Ignore storage quota errors
    }
  }, [exam, editing]);

  useEffect(() => {
    if (!communityId) return;
    let active = true;
    getCoursesRequest({ communityId, token })
      .then((list) => {
        if (!active) return;
        setCourses(Array.isArray(list) ? list : []);
      })
      .catch(() => {
        if (active) setCourses([]);
      });
    return () => {
      active = false;
    };
  }, [communityId, token]);

  useEffect(() => {
    if (!scrollTarget || view !== "edit") return;
    const element = scrollTarget === "title" ? titleRef.current : cardRefs.current[scrollTarget];
    if (element) {
      element.scrollIntoView({ behavior: "smooth", block: "center" });
      (scrollTarget === "title" ? element : element.querySelector("[data-question-text]"))?.focus({ preventScroll: true });
    }
    setScrollTarget(null);
  }, [scrollTarget, view]);

  const selectedCommunity = serverCommunities.findCommunity(communityId) ?? findCommunity(communityId);
  const branchOptions = selectedCommunity?.branches ?? [];
  const durations = DURATIONS.includes(duration) ? DURATIONS : [...DURATIONS, duration].sort((a, b) => a - b);
  const totalPoints = questions.reduce((sum, q) => sum + Math.max(1, Number(q.points ?? 1)), 0);
  const readyCount = questions.filter((question) => issuesOf(question).length === 0).length;
  const hasContent =
    title.trim() || description.trim() || questions.some((question) => question.text.trim() || question.imageMediaId);
  const backTo = editing ? examPath(editing.id) : "/community/exams?tab=mine";
  const pageTitle = t(editing ? "community.exams.edit" : "community.nav.createExam");

  function update(changes) {
    setExam((current) => ({ ...current, ...changes }));
    setError(null);
    setIsConfirmingDiscard(false);
  }

  function setQuestions(change) {
    setExam((current) => ({ ...current, questions: change(current.questions) }));
    setError(null);
    setIsConfirmingDiscard(false);
  }

  function updateQuestion(id, changes) {
    setQuestions((current) => current.map((question) => (question.id === id ? { ...question, ...changes } : question)));
  }

  function addQuestion() {
    if (questions.length >= MAX_QUESTIONS) return;
    const question = newQuestion("MultipleChoice", t("community.exams.builder.trueLabel"), t("community.exams.builder.falseLabel"));
    setQuestions((current) => [...current, question]);
    setView("edit");
    setScrollTarget(question.id);
  }

  function moveQuestion(index, step) {
    setQuestions((current) => {
      const next = [...current];
      [next[index], next[index + step]] = [next[index + step], next[index]];
      return next;
    });
  }

  function duplicateQuestion(index) {
    if (questions.length >= MAX_QUESTIONS) return;
    const copy = { ...toEditable(questions[index]), id: crypto.randomUUID() };
    setQuestions((current) => [...current.slice(0, index + 1), copy, ...current.slice(index + 1)]);
    setScrollTarget(copy.id);
  }

  function removeQuestion(id) {
    setQuestions((current) => current.filter((question) => question.id !== id));
  }

  function jumpTo(id) {
    setView("edit");
    setScrollTarget(id);
  }

  function discardDraft() {
    if (!isConfirmingDiscard) {
      setIsConfirmingDiscard(true);
      return;
    }

    localStorage.removeItem(DRAFT_KEY);
    setExam({
      title: "",
      description: "",
      communityId: defaultCommunityId,
      branchId: "",
      courseId: "",
      duration: 15,
      passingScore: "",
      maxAttempts: "",
      startsAtLocal: "",
      endsAtLocal: "",
      showResultsImmediately: true,
      showCorrectAnswers: true,
      questions: [newQuestion()],
    });
    setShowIssues(false);
    setError(null);
    setIsConfirmingDiscard(false);
    setScrollTarget("title");
  }

  async function submitWithStatus(targetStatus) {
    if (isSaving) return;

    if (!title.trim()) {
      setShowIssues(true);
      setError(t("community.exams.errors.title"));
      setView("edit");
      setScrollTarget("title");
      return;
    }

    if (targetStatus === "Published" || questions.some((q) => String(q.text ?? "").trim())) {
      const firstInvalid = questions.findIndex((question) => issuesOf(question).length > 0);
      if (firstInvalid !== -1) {
        setShowIssues(true);
        const issue = issuesOf(questions[firstInvalid])[0];
        const errorKey = { text: "question", options: "options", answer: "answer", points: "points" }[issue] || "question";
        setError(t(`community.exams.errors.${errorKey}`, { number: firstInvalid + 1 }));
        setView("edit");
        setScrollTarget(questions[firstInvalid].id);
        return;
      }
    }

    const parsedPassingScore =
      passingScore === "" || passingScore === null || passingScore === undefined ? null : Number(passingScore);
    if (parsedPassingScore !== null && (Number.isNaN(parsedPassingScore) || parsedPassingScore < 0 || parsedPassingScore > totalPoints)) {
      setError(t("community.exams.errors.passingScoreRange", { max: totalPoints }));
      return;
    }

    const parsedMaxAttempts =
      maxAttempts === "" || maxAttempts === null || maxAttempts === undefined ? null : Number(maxAttempts);
    if (parsedMaxAttempts !== null && (Number.isNaN(parsedMaxAttempts) || parsedMaxAttempts < 1)) {
      setError(t("community.exams.errors.maxAttemptsMin"));
      return;
    }

    const startsAtUtc = toUtcIsoFromLocal(startsAtLocal);
    const endsAtUtc = toUtcIsoFromLocal(endsAtLocal);
    if (startsAtUtc && endsAtUtc && new Date(endsAtUtc) <= new Date(startsAtUtc)) {
      setError(t("community.exams.errors.scheduleOrder"));
      return;
    }

    const readyQuestions = questions
      .filter((q) => issuesOf(q).length === 0)
      .map((q, index) => toBackendQuestionPayload(q, index));

    const payload = {
      communityId,
      branchId: branchId || null,
      courseId: courseId || null,
      title: title.trim(),
      description: description.trim(),
      durationMinutes: Number(duration),
      passingScore: parsedPassingScore,
      maxAttempts: parsedMaxAttempts,
      startsAtUtc,
      endsAtUtc,
      showResultsImmediately: Boolean(showResultsImmediately),
      showCorrectAnswers: Boolean(showCorrectAnswers),
      status: targetStatus,
      questions: readyQuestions,
    };

    setIsSaving(true);
    setError(null);
    try {
      let saved;
      if (editing) {
        saved = await exams.updateExam(editing.id, payload);
      } else {
        saved = await exams.createExam(payload);
        localStorage.removeItem(DRAFT_KEY);
      }
      navigate(examPath(saved.id), { replace: true });
    } catch (err) {
      setError(translateExamMessage(t, extractExamError(err).formError));
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <>
      <StudyHeader title={pageTitle} backTo={backTo}>
        <div className="builder-header">
          <div className="study-tabs builder-header__tabs" role="tablist" aria-label={t("community.exams.builder.viewLabel")}>
            {["edit", "preview"].map((item) => (
              <button
                key={item}
                type="button"
                role="tab"
                aria-selected={view === item}
                className="study-tabs__tab"
                onClick={() => {
                  setView(item);
                  window.scrollTo({ top: 0, behavior: "smooth" });
                }}
              >
                <Icon name={item === "edit" ? "feather" : "eye"} size={16} />
                {t(`community.exams.builder.views.${item}`)}
              </button>
            ))}
          </div>
        </div>
      </StudyHeader>

      <form className="builder" noValidate onSubmit={(e) => { e.preventDefault(); submitWithStatus(editing ? editing.status : "Published"); }}>
        <div className="builder__main">
          {view === "edit" ? (
            <>
              <section className="builder-cover" style={{ "--track": selectedCommunity?.color }}>
                <p className="builder-cover__intro">{t("community.exams.builder.intro")}</p>
                <input
                  ref={titleRef}
                  className="builder-cover__title"
                  dir="auto"
                  value={title}
                  maxLength={MAX_TITLE_LENGTH}
                  placeholder={t("community.exams.form.titlePlaceholder")}
                  aria-label={t("community.exams.form.title")}
                  aria-invalid={showIssues && !title.trim()}
                  onChange={(event) => update({ title: event.target.value })}
                />
                <textarea
                  className="builder-cover__description"
                  dir="auto"
                  rows={2}
                  maxLength={300}
                  value={description}
                  placeholder={t("community.exams.form.descriptionPlaceholder")}
                  aria-label={t("community.exams.form.description")}
                  onChange={(event) => update({ description: event.target.value })}
                />
              </section>

              {questions.map((question, index) => (
                <QuestionCard
                  key={question.id}
                  question={question}
                  index={index}
                  total={questions.length}
                  showIssues={showIssues}
                  token={token}
                  cardRef={(element) => {
                    cardRefs.current[question.id] = element;
                  }}
                  onChange={(changes) => updateQuestion(question.id, changes)}
                  onMove={(step) => moveQuestion(index, step)}
                  onDuplicate={() => duplicateQuestion(index)}
                  onRemove={() => removeQuestion(question.id)}
                />
              ))}

              {questions.length < MAX_QUESTIONS ? (
                <button type="button" className="builder-add" onClick={addQuestion}>
                  <Icon name="plus" size={18} strokeWidth={2.5} />
                  {t("community.exams.form.addQuestion")}
                </button>
              ) : (
                <p className="exam-editor__hint">{t("community.exams.builder.limit", { count: MAX_QUESTIONS })}</p>
              )}
            </>
          ) : (
            <BuilderPreview {...exam} />
          )}
        </div>

        <aside className="builder__side">
          <section className="builder-panel">
            <h2 className="builder-panel__title">
              <Icon name="layers" size={16} />
              {t("community.exams.builder.settings")}
            </h2>

            <label className="exam-field">
              <span>{t("community.composer.community")}</span>
              <select
                value={communityId}
                onChange={(event) => update({ communityId: event.target.value, branchId: "", courseId: "" })}
              >
                {allCommunities.map((place) => (
                  <option key={place.id} value={place.id}>
                    {localName(place, language)}
                  </option>
                ))}
              </select>
            </label>

            <label className="exam-field">
              <span>{t("community.composer.branch")}</span>
              <select value={branchId} onChange={(event) => update({ branchId: event.target.value })}>
                <option value="">{t("community.composer.noBranch")}</option>
                {branchOptions.map((branch) => (
                  <option key={branch.id} value={branch.id}>
                    {localName(branch, language)}
                  </option>
                ))}
              </select>
            </label>

            <label className="exam-field">
              <span>{t("community.exams.builder.course")}</span>
              <select value={courseId} onChange={(event) => update({ courseId: event.target.value })}>
                <option value="">{t("community.exams.builder.noCourse")}</option>
                {courses.map((course) => (
                  <option key={course.id} value={course.id}>
                    {course.title}
                  </option>
                ))}
              </select>
            </label>

            <label className="exam-field">
              <span>{t("community.exams.form.duration")}</span>
              <select value={duration} onChange={(event) => update({ duration: Number(event.target.value) })}>
                {durations.map((minutes) => (
                  <option key={minutes} value={minutes}>
                    {t("community.exams.minutes", { count: minutes })}
                  </option>
                ))}
              </select>
            </label>

            <div className="exam-field">
              <span>{t("community.exams.builder.totalScore")}</span>
              <strong style={{ fontSize: "15px" }}>{t("community.exams.pointsLabel", { count: totalPoints })}</strong>
            </div>

            <label className="exam-field">
              <span>{t("community.exams.builder.passingScore")}</span>
              <input
                type="number"
                min={0}
                max={Math.max(totalPoints, 0)}
                value={passingScore}
                placeholder={t("community.exams.builder.optionalPlaceholder")}
                onChange={(e) => update({ passingScore: e.target.value === "" ? "" : Number(e.target.value) })}
              />
            </label>

            <label className="exam-field">
              <span>{t("community.exams.builder.maxAttempts")}</span>
              <input
                type="number"
                min={1}
                max={1000}
                value={maxAttempts}
                placeholder={t("community.exams.builder.unlimitedPlaceholder")}
                onChange={(e) => update({ maxAttempts: e.target.value === "" ? "" : Number(e.target.value) })}
              />
            </label>

            <label className="exam-field">
              <span>{t("community.exams.builder.startsAt")}</span>
              <input
                type="datetime-local"
                value={startsAtLocal}
                onChange={(e) => update({ startsAtLocal: e.target.value })}
              />
            </label>

            <label className="exam-field">
              <span>{t("community.exams.builder.endsAt")}</span>
              <input
                type="datetime-local"
                value={endsAtLocal}
                onChange={(e) => update({ endsAtLocal: e.target.value })}
              />
            </label>

            <label className="builder-check">
              <input
                type="checkbox"
                checked={showResultsImmediately}
                onChange={(e) => update({ showResultsImmediately: e.target.checked })}
              />
              {t("community.exams.builder.showResultsImmediately")}
            </label>

            <label className="builder-check">
              <input
                type="checkbox"
                checked={showCorrectAnswers}
                onChange={(e) => update({ showCorrectAnswers: e.target.checked })}
              />
              {t("community.exams.builder.showCorrectAnswers")}
            </label>
          </section>

          <section className="builder-panel">
            <h2 className="builder-panel__title">
              <Icon name="checkSquare" size={16} />
              {t("community.exams.builder.questionsPanel")}
              <span className="builder-panel__count">
                {t("community.exams.builder.readyCount", { ready: readyCount, total: questions.length })}
              </span>
            </h2>

            <span className="builder-progress" aria-hidden="true">
              <span style={{ width: `${(readyCount / questions.length) * 100}%` }} />
            </span>

            <ol className="builder-map">
              {questions.map((question, index) => {
                const isReady = issuesOf(question).length === 0;
                const state = isReady ? "is-ready" : showIssues ? "is-invalid" : "";

                return (
                  <li key={question.id}>
                    <button
                      type="button"
                      className={`builder-map__item ${state}`}
                      aria-label={t("community.exams.builder.jumpTo", { number: index + 1 })}
                      title={t("community.exams.builder.jumpTo", { number: index + 1 })}
                      onClick={() => jumpTo(question.id)}
                    >
                      {index + 1}
                    </button>
                  </li>
                );
              })}
              {questions.length < MAX_QUESTIONS && (
                <li>
                  <button
                    type="button"
                    className="builder-map__item builder-map__item--add"
                    aria-label={t("community.exams.form.addQuestion")}
                    title={t("community.exams.form.addQuestion")}
                    onClick={addQuestion}
                  >
                    <Icon name="plus" size={16} strokeWidth={2.5} />
                  </button>
                </li>
              )}
            </ol>
          </section>

          <section className="builder-panel builder-panel--actions">
            {error && (
              <p className="exam-error" role="alert">
                {error}
              </p>
            )}

            {editing ? (
              <>
                <button
                  type="button"
                  className="exam-button builder-publish"
                  disabled={isSaving}
                  onClick={() => submitWithStatus(editing.status)}
                >
                  <Icon name="check" size={16} />
                  {isSaving ? t("community.exams.builder.saving") : t("community.exams.form.save")}
                </button>
                <button
                  type="button"
                  className="exam-button exam-button--ghost"
                  disabled={isSaving}
                  onClick={() =>
                    submitWithStatus(String(editing.status).toLowerCase() === "draft" ? "Published" : "Draft")
                  }
                >
                  <Icon name={String(editing.status).toLowerCase() === "draft" ? "send" : "eyeOff"} size={16} />
                  {t(
                    String(editing.status).toLowerCase() === "draft"
                      ? "community.exams.publishAction"
                      : "community.exams.unpublishAction",
                  )}
                </button>
              </>
            ) : (
              <>
                <button
                  type="button"
                  className="exam-button builder-publish"
                  disabled={isSaving}
                  onClick={() => submitWithStatus("Published")}
                >
                  <Icon name="send" size={16} />
                  {isSaving ? t("community.exams.builder.saving") : t("community.exams.form.publish")}
                </button>
                <button
                  type="button"
                  className="exam-button exam-button--ghost"
                  disabled={isSaving}
                  onClick={() => submitWithStatus("Draft")}
                >
                  <Icon name="draft" size={16} />
                  {t("community.exams.builder.saveDraft")}
                </button>
              </>
            )}

            <Link to={backTo} className="exam-button exam-button--ghost">
              {t("community.exams.form.cancel")}
            </Link>

            {editing?.latestVersionHasAttempts && (
              <p className="builder-panel__note">
                {t("community.exams.builder.versioningNote", { version: (editing.versionNumber ?? 1) + 1 })}
              </p>
            )}

            {!editing && hasContent && (
              <div className="builder-draft">
                <span>
                  <Icon name="draft" size={14} />
                  {t("community.exams.builder.draftSaved")}
                </span>
                <button type="button" className={isConfirmingDiscard ? "is-confirming" : ""} onClick={discardDraft}>
                  {t(isConfirmingDiscard ? "community.exams.builder.discardConfirm" : "community.exams.builder.discard")}
                </button>
              </div>
            )}
          </section>
        </aside>
      </form>
    </>
  );
}

function ExamEditorPage() {
  const { t } = useTranslation();
  const { examId } = useParams();
  const { exams } = useOutletContext();
  const [loadedExam, setLoadedExam] = useState(null);
  const [isLoading, setIsLoading] = useState(Boolean(examId));
  const [loadError, setLoadError] = useState(null);

  const { loadExamForAuthoring } = exams;

  useEffect(() => {
    if (!examId || !exams.canAuthorExams) {
      setIsLoading(false);
      return;
    }

    let active = true;
    setIsLoading(true);
    setLoadError(null);

    loadExamForAuthoring(examId, { force: true })
      .then((data) => {
        if (!active) return;
        setLoadedExam(data);
      })
      .catch((err) => {
        if (!active) return;
        setLoadError(extractExamError(err));
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [examId, exams.canAuthorExams, loadExamForAuthoring]);

  if (!exams.canAuthorExams) {
    return (
      <>
        <StudyHeader title={t("community.nav.createExam")} backTo="/community/exams" />
        <EmptyState icon="lock" title={t("community.exams.lockedTitle")} text={t("community.exams.onlyAuthors")}>
          <Link to="/community/exams" className="search-clear">
            {t("community.nav.exams")}
          </Link>
        </EmptyState>
      </>
    );
  }

  if (examId && isLoading) {
    return (
      <>
        <StudyHeader title={t("community.exams.edit")} backTo="/community/exams?tab=mine" />
        <EmptyState icon="checkSquare" title={t("community.exams.loadingExam")} />
      </>
    );
  }

  if (examId && (loadError || !loadedExam)) {
    const isForbidden = loadError?.status === 403;
    return (
      <>
        <StudyHeader title={t("community.exams.notFound")} backTo="/community/exams?tab=mine" />
        <EmptyState
          icon={isForbidden ? "lock" : "search"}
          title={t(isForbidden ? "community.exams.lockedTitle" : "community.exams.notFound")}
          text={loadError ? translateExamMessage(t, loadError.formError) : t("community.exams.notFoundText")}
        >
          <Link to={CREATE_EXAM_PATH} className="search-clear">
            {t("community.nav.createExam")}
          </Link>
        </EmptyState>
      </>
    );
  }

  return <ExamEditor key={examId ?? "new"} editing={examId ? loadedExam : null} />;
}

export default ExamEditorPage;
