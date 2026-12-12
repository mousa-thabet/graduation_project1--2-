/**
 * يشغّل طلب HTTP قابل للإلغاء بعد microtask واحدة حتى لا تُلغي إعادة التركيب الفورية
 * في React StrictMode الطلب الأول وتُسبب TaskCanceledException غير ضروري في الخادم،
 * مع الإبقاء على AbortController وإلغاء الطلب الفعلي عند تغيير المدخلات أو مغادرة الصفحة.
 */
export function runAbortableEffect(startRequest, { onSuccess, onError } = {}) {
  const controller = new AbortController();
  let isCancelled = false;
  let hasStarted = false;

  queueMicrotask(() => {
    if (isCancelled) return;
    hasStarted = true;

    let requestPromise;
    try {
      requestPromise = Promise.resolve(startRequest(controller.signal));
    } catch (err) {
      if (!isCancelled && !controller.signal.aborted) {
        onError?.(err);
      }
      return;
    }

    requestPromise.then(
      (res) => {
        if (isCancelled || controller.signal.aborted) return;
        onSuccess?.(res);
      },
      (err) => {
        if (isCancelled || controller.signal.aborted) return;
        onError?.(err);
      },
    );
  });

  return () => {
    isCancelled = true;
    if (hasStarted && !controller.signal.aborted) {
      controller.abort();
    }
  };
}
