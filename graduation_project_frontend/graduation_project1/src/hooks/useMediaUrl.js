import { useEffect, useState } from "react";
import { resolveMediaContentUrl } from "../api/media.js";
import { getMedia } from "../utils/mediaStore.js";

// رابط وسائط قادم من الخادم أو رابط مطلق: لا يُقرأ من IndexedDB
export const isRemoteMedia = (mediaId) =>
  typeof mediaId === "string" &&
  (mediaId.startsWith("/api/media/") || /^(https?:|blob:|data:)/i.test(mediaId));

// ملف ثابت من مجلد public (مثل فيديوهات الدورات التجريبية): رقمه هو رابطه، ومش محفوظ بـ IndexedDB
export const isStaticMedia = (mediaId) =>
  typeof mediaId === "string" && mediaId.startsWith("/") && !isRemoteMedia(mediaId);

/**
 * رابط مؤقت (blob) لملف محفوظ في IndexedDB، أو رابط وسائط من الخادم، أو ملف ثابت من public.
 * يرجع: { url, isLoading }  •  mediaId فاضي = ما في ملف
 */
export function useMediaUrl(mediaId) {
  const [state, setState] = useState({ mediaId: null, url: null });
  const isRemote = isRemoteMedia(mediaId);
  const isStatic = isStaticMedia(mediaId);

  useEffect(() => {
    if (!mediaId || isStatic || isRemote) return;
    let url = null;
    let isCancelled = false;

    getMedia(mediaId)
      .then((file) => {
        if (isCancelled) return;
        url = file ? URL.createObjectURL(file) : null;
        setState({ mediaId, url });
      })
      .catch(() => {
        if (!isCancelled) setState({ mediaId, url: null });
      });

    return () => {
      isCancelled = true;
      if (url) URL.revokeObjectURL(url);
    };
  }, [mediaId, isStatic, isRemote]);

  if (isRemote) return { url: resolveMediaContentUrl(mediaId), isLoading: false };
  if (isStatic) return { url: mediaId, isLoading: false };

  // نتيجة ملف قديم ما بتنفع للملف الجديد
  const isCurrent = state.mediaId === mediaId;

  return { url: isCurrent ? state.url : null, isLoading: Boolean(mediaId) && !isCurrent };
}
