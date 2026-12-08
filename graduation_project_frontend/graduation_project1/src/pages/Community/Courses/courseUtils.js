// أدوات مشتركة بين صفحات الدورات

// رابط دورة (ومعه درس معيّن اختياريًا)
export const coursePath = (id, lessonId) =>
  lessonId ? `/community/courses/${id}?lesson=${lessonId}` : `/community/courses/${id}`;

// عدد الدروس (من إجمالي الدورة من الخادم أو من مصفوفة الدروس)
export const lessonCountOf = (course) => {
  if (typeof course?.lessonCount === "number") return course.lessonCount;
  if (typeof course?.totalLessonsCount === "number") return course.totalLessonsCount;
  return Array.isArray(course?.lessons) ? course.lessons.length : 0;
};

// مجموع مدة الدروس بالدقائق
export const totalMinutes = (course) => {
  if (typeof course?.totalDurationMinutes === "number" && (!course?.lessons?.length || course.totalDurationMinutes > 0)) {
    return course.totalDurationMinutes;
  }
  return Array.isArray(course?.lessons)
    ? course.lessons.reduce((sum, lesson) => sum + Number(lesson.duration ?? lesson.durationMinutes ?? 0), 0)
    : 0;
};

// مسودة: بس صاحبها بيشوفها (بصفحة "دوراتي")، وما بتظهر بقائمة الدورات ولا بالحساب
export const isDraft = (course) => String(course?.status ?? "").toLowerCase() === "draft";

// جاهزة للنشر
export const isCourseReady = (course) =>
  Boolean(course?.title?.trim()) &&
  Array.isArray(course?.lessons) &&
  course.lessons.length > 0 &&
  course.lessons.every((lesson) => lesson.title?.trim() && (lesson.video || lesson.notes?.trim()));

// تبويبات صفحة الدورات: كل الدورات، المسجّلة، ودوراتي
export const COURSE_TABS = ["all", "enrolled", "mine"];
export const coursesTabPath = (tab) => (tab === "all" ? "/community/courses" : `/community/courses?tab=${tab}`);

// "دوراتي" (استوديو الدورات)
export const STUDIO_PATH = coursesTabPath("mine");
export const newCoursePath = () => "/community/courses/new";
export const editCoursePath = (id) => `/community/courses/${id}/edit`;
