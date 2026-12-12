// أدوات مشتركة بين صفحات الامتحانات

// رابط امتحان (أو محاولة/نتيجة معيّنة اختياريًا)
export const examPath = (id, attemptId) =>
  attemptId ? `/community/exams/${id}?attemptId=${encodeURIComponent(attemptId)}` : `/community/exams/${id}`;

export const examAttemptsPath = (id) => `/community/exams/${id}/attempts`;

// قسم إنشاء امتحان
export const CREATE_EXAM_PATH = "/community/create-exam";
export const editExamPath = (id) => `${CREATE_EXAM_PATH}/${id}`;

// عدد الأسئلة
export const questionCountOf = (exam) => {
  if (typeof exam?.questionCount === "number") return exam.questionCount;
  if (typeof exam?.totalQuestions === "number") return exam.totalQuestions;
  return Array.isArray(exam?.questions) ? exam.questions.length : 0;
};

// مدة الامتحان بالدقائق
export const durationMinutesOf = (exam) =>
  Number(exam?.durationMinutes ?? exam?.duration ?? 0);

// حروف الخيارات: أ ب ج د هـ (أو A B C D E بالإنجليزي)
const LETTERS = {
  ar: ["أ", "ب", "ج", "د", "هـ"],
  en: ["A", "B", "C", "D", "E"],
};

export function optionLetter(index, language) {
  return (LETTERS[language] ?? LETTERS.ar)[index] ?? String(index + 1);
}

// نسبة العلامة المئوية
export const percentOf = ({ score, total, totalQuestions, percentage }) => {
  if (typeof percentage === "number" && !Number.isNaN(percentage)) {
    return Math.round(percentage);
  }
  const denom = Number(total ?? totalQuestions ?? 0);
  return denom > 0 ? Math.round((Number(score ?? 0) / denom) * 100) : 0;
};
