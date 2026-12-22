import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { ApiError } from "../api/client.js";
import {
  buildMediaContentPath,
  isGuid,
  resolveMediaContentUrl,
  uploadPostAttachmentRequest,
  validatePostAttachmentFile,
} from "../api/media.js";
import { extractPostError } from "../api/postErrors.js";
import {
  addCommentRequest,
  createPostRequest,
  deleteCommentRequest,
  deletePostRequest,
  getBranchPostsRequest,
  getCommunityPostsRequest,
  getFeedRequest,
  getPostByIdRequest,
  getPostCommentsRequest,
  getPostLikesRequest,
  getPostPollRequest,
  getPostsRequest,
  getSavedPostsRequest,
  retractPollVoteRequest,
  toggleCommentLikeRequest,
  togglePostLikeRequest,
  togglePostSaveRequest,
  updateCommentRequest,
  updatePostRequest,
  votePollRequest,
} from "../api/posts.js";
import { runAbortableEffect } from "../utils/abortableEffect.js";
import { useAuth } from "./useAuth.js";

const HASHTAG_RE = /(?:^|\s)#([\p{L}\p{N}_-]{1,100})/gu;
const MAX_TAGS_PER_POST = 10;

export function extractHashtags(text, explicitTags = []) {
  const seen = new Set();
  const tags = [];

  for (const raw of explicitTags || []) {
    const clean = String(raw ?? "").replace(/^#/, "").trim();
    if (!clean) continue;
    const key = clean.toLowerCase();
    if (!seen.has(key)) {
      seen.add(key);
      tags.push(clean.slice(0, 100));
    }
  }

  if (typeof text === "string") {
    for (const match of text.matchAll(HASHTAG_RE)) {
      const clean = match[1]?.trim();
      if (!clean) continue;
      const key = clean.toLowerCase();
      if (!seen.has(key)) {
        seen.add(key);
        tags.push(clean);
      }
      if (tags.length >= MAX_TAGS_PER_POST) break;
    }
  }

  return tags.slice(0, MAX_TAGS_PER_POST);
}

function toTimestamp(isoString) {
  if (!isoString) return Date.now();
  const parsed = Date.parse(isoString);
  return Number.isFinite(parsed) ? parsed : Date.now();
}

function toBackendType(rawType) {
  const normalized = String(rawType ?? "Post").trim().toLowerCase();
  if (normalized === "question" || normalized === "questions") return "Question";
  if (normalized === "live") return "Live";
  if (normalized === "video" || normalized === "videos") return "Video";
  return "Post";
}

export function mapMediaSummary(item) {
  if (!item?.mediaId) return null;
  return {
    id: item.id,
    mediaId: item.mediaId,
    type: String(item.type || "Image").toLowerCase(),
    name: item.name ?? "",
    sortOrder: item.sortOrder ?? 0,
    src: resolveMediaContentUrl(buildMediaContentPath(item.mediaId)),
  };
}

export function mapPollResponse(pollDto) {
  if (!pollDto) return null;
  const options = Array.isArray(pollDto.options) ? pollDto.options : [];
  return {
    id: pollDto.pollId,
    postId: pollDto.postId,
    totalVotes: pollDto.totalVotes ?? 0,
    myVote: pollDto.myVoteOptionId ?? null,
    hasVoted: Boolean(pollDto.hasVoted),
    options: [...options]
      .sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0))
      .map((opt) => ({
        id: opt.optionId,
        text: opt.text,
        votes: opt.voteCount ?? 0,
        percentage: opt.percentage ?? 0,
      })),
  };
}

export function mapCommentResponse(commentDto, { currentUserId = null, likedCommentIds } = {}) {
  const authorHandle = commentDto.authorUserName ?? "";
  return {
    id: commentDto.id,
    postId: commentDto.postId,
    author: {
      id: commentDto.authorId,
      handle: authorHandle,
      name: commentDto.authorDisplayName || authorHandle,
      avatar: null,
      badges: [],
    },
    parentId: commentDto.parentCommentId ?? null,
    replyTo: commentDto.replyToHandle ?? null,
    text: commentDto.text ?? "",
    likes: commentDto.likeCount ?? 0,
    replyCount: commentDto.replyCount ?? 0,
    reports: 0,
    isMine: Boolean(currentUserId && commentDto.authorId === currentUserId),
    isLiked: Boolean(likedCommentIds?.has(commentDto.id)),
    isReported: false,
    createdAt: toTimestamp(commentDto.createdAtUtc),
    editedAt: commentDto.updatedAtUtc ? toTimestamp(commentDto.updatedAtUtc) : null,
  };
}

export function mapPostResponse(
  postDto,
  { currentUserId = null, likedPostIds, savedPostIds, commentsByPost, pollByPost, likedCommentIds } = {},
) {
  const id = postDto.id ?? postDto.postId;
  const authorHandle = postDto.authorUserName ?? "";
  const mediaList = Array.isArray(postDto.media) ? postDto.media.map(mapMediaSummary).filter(Boolean) : [];
  const rawComments = commentsByPost?.[id] ?? [];
  const pollDto = pollByPost?.[id] ?? null;

  const hasAchievement =
    postDto.achievementMinutes != null ||
    Boolean(postDto.achievementTask) ||
    postDto.achievementStreak != null;

  return {
    id,
    author: {
      id: postDto.authorId,
      handle: authorHandle,
      name: postDto.authorDisplayName || authorHandle,
      avatar: null,
      badges: [],
    },
    section: postDto.section ?? "Study",
    type: String(postDto.type || "Post").toLowerCase(),
    communityId: postDto.communityId ?? null,
    communityNameAr: postDto.communityNameAr ?? null,
    communityNameEn: postDto.communityNameEn ?? null,
    branchId: postDto.branchId ?? null,
    branchNameAr: postDto.branchNameAr ?? null,
    branchNameEn: postDto.branchNameEn ?? null,
    text: postDto.text ?? "",
    tags: Array.isArray(postDto.tags) ? postDto.tags : [],
    media: mediaList[0] ?? null,
    mediaList,
    achievement: hasAchievement
      ? {
          minutes: postDto.achievementMinutes ?? 0,
          task: postDto.achievementTask ?? "",
          streak: postDto.achievementStreak ?? 0,
        }
      : null,
    ...(postDto.achievementMinutes != null ? { kind: "achievement" } : {}),
    live: postDto.liveStatus
      ? {
          status: String(postDto.liveStatus).toLowerCase(),
          startedAt: postDto.liveStartedAtUtc ? toTimestamp(postDto.liveStartedAtUtc) : null,
          endedAt: postDto.liveEndedAtUtc ? toTimestamp(postDto.liveEndedAtUtc) : null,
          isRecorded: Boolean(postDto.liveIsRecorded),
          thumbnailMediaId: postDto.liveThumbnailMediaId ?? null,
        }
      : null,
    poll: mapPollResponse(pollDto),
    likes: postDto.likeCount ?? 0,
    saveCount: postDto.saveCount ?? 0,
    commentCount: postDto.commentCount ?? rawComments.length,
    reports: 0,
    isMine: Boolean(currentUserId && postDto.authorId === currentUserId),
    isLiked: Boolean(likedPostIds?.has(id)),
    isSaved: Boolean(savedPostIds?.has(id)),
    isReported: false,
    comments: rawComments.map((c) => mapCommentResponse(c, { currentUserId, likedCommentIds })),
    createdAt: toTimestamp(postDto.createdAtUtc ?? postDto.postCreatedAtUtc),
    editedAt: (postDto.updatedAtUtc ?? postDto.postUpdatedAtUtc)
      ? toTimestamp(postDto.updatedAtUtc ?? postDto.postUpdatedAtUtc)
      : null,
    savedAt: postDto.savedAtUtc ? toTimestamp(postDto.savedAtUtc) : null,
  };
}

function mergeUniqueById(existing, incoming, { prepend = false } = {}) {
  const byId = new Map();
  const order = [];
  const first = prepend ? incoming : existing;
  const second = prepend ? existing : incoming;

  for (const item of [...first, ...second]) {
    const id = item.id ?? item.postId;
    if (!id) continue;
    if (!byId.has(id)) {
      order.push(id);
    }
    byId.set(id, item);
  }

  return order.map((id) => byId.get(id));
}

/**
 * إدارة المنشورات والتغذية والتعليقات والتفاعلات من الخادم الفعلي.
 * يحلّ مكان البيانات التجريبية وlocalStorage، دون حذف البيانات المحلية القديمة.
 */
export function useStudyPosts({ section = "Study" } = {}) {
  const { token, user } = useAuth();
  const currentUserId = user?.id ?? null;

  const [query, setQueryState] = useState({
    mode: "all", // "all" | "following" | "community" | "branch"
    type: null,
    tag: null,
    search: null,
    communityId: null,
    branchId: null,
  });

  const [rawPosts, setRawPosts] = useState([]);
  const [savedRawPosts, setSavedRawPosts] = useState([]);
  const [commentsByPost, setCommentsByPost] = useState({});
  const [commentLoading, setCommentLoading] = useState({});
  const [commentErrors, setCommentErrors] = useState({});
  const [pollByPost, setPollByPost] = useState({});
  const [likedPostIds, setLikedPostIds] = useState(() => new Set());
  const [savedPostIds, setSavedPostIds] = useState(() => new Set());
  const [likedCommentIds, setLikedCommentIds] = useState(() => new Set());

  const [pageInfo, setPageInfo] = useState({ page: 1, totalPages: 0, hasNextPage: false });
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingMore, setIsLoadingMore] = useState(false);
  const [error, setError] = useState(null);
  const [reloadTick, setReloadTick] = useState(0);

  const pollByPostRef = useRef(pollByPost);
  pollByPostRef.current = pollByPost;

  const setQuery = useCallback((nextOrUpdater) => {
    setQueryState((current) => {
      const next = typeof nextOrUpdater === "function" ? nextOrUpdater(current) : { ...current, ...nextOrUpdater };
      const unchanged =
        next.mode === current.mode &&
        next.type === current.type &&
        next.tag === current.tag &&
        next.search === current.search &&
        next.communityId === current.communityId &&
        next.branchId === current.branchId;
      return unchanged ? current : next;
    });
  }, []);

  const fetchPostsPage = useCallback(
    async (pageNumber, signal) => {
      const normalizedType = query.type ? toBackendType(query.type) : undefined;
      if (query.mode === "following") {
        if (!token) {
          return { items: [], page: 1, totalPages: 0, hasNextPage: false };
        }
        return getFeedRequest(
          { page: pageNumber, pageSize: 20, section, type: normalizedType, includeOwn: true },
          { token, signal },
        );
      }

      if (query.mode === "branch" && query.communityId && query.branchId) {
        return getBranchPostsRequest(
          query.communityId,
          query.branchId,
          { page: pageNumber, pageSize: 20, type: normalizedType, search: query.search },
          { token, signal },
        );
      }

      if (query.mode === "community" && query.communityId) {
        return getCommunityPostsRequest(
          query.communityId,
          { page: pageNumber, pageSize: 20, branchId: query.branchId, type: normalizedType, search: query.search },
          { token, signal },
        );
      }

      return getPostsRequest(
        {
          page: pageNumber,
          pageSize: 20,
          section,
          type: normalizedType,
          tag: query.tag,
          search: query.search,
        },
        { token, signal },
      );
    },
    [query, section, token],
  );

  // Hydrate saved posts IDs whenever authenticated
  useEffect(() => {
    if (!token) {
      setSavedRawPosts([]);
      setSavedPostIds(new Set());
      setLikedPostIds(new Set());
      setLikedCommentIds(new Set());
      return undefined;
    }

    return runAbortableEffect(
      (signal) => getSavedPostsRequest({ page: 1, pageSize: 50 }, { token, signal }),
      {
        onSuccess(res) {
          const items = Array.isArray(res?.items) ? res.items : [];
          setSavedRawPosts(items);
          setSavedPostIds(new Set(items.map((item) => item.postId)));
        },
        // Silently ignore background saved-state hydration failure; Saved page handles explicit errors
      },
    );
  }, [token, reloadTick]);

  // Fetch active list (page 1)
  useEffect(() => {
    setIsLoading(true);
    setError(null);

    return runAbortableEffect(
      (signal) => fetchPostsPage(1, signal),
      {
        onSuccess(res) {
          const items = Array.isArray(res?.items) ? res.items : [];
          setRawPosts(items);
          setPageInfo({
            page: res?.page ?? 1,
            totalPages: res?.totalPages ?? 0,
            hasNextPage: Boolean(res?.hasNextPage),
          });
          setIsLoading(false);
        },
        onError(err) {
          setRawPosts([]);
          setError(extractPostError(err));
          setIsLoading(false);
        },
      },
    );
  }, [fetchPostsPage, reloadTick]);

  const reload = useCallback(() => {
    setReloadTick((n) => n + 1);
  }, []);

  const loadMore = useCallback(async () => {
    if (isLoading || isLoadingMore || !pageInfo.hasNextPage) return;
    setIsLoadingMore(true);
    setError(null);
    try {
      const nextPage = pageInfo.page + 1;
      const res = await fetchPostsPage(nextPage);
      const items = Array.isArray(res?.items) ? res.items : [];
      setRawPosts((current) => mergeUniqueById(current, items));
      setPageInfo({
        page: res?.page ?? nextPage,
        totalPages: res?.totalPages ?? 0,
        hasNextPage: Boolean(res?.hasNextPage),
      });
    } catch (err) {
      setError(extractPostError(err));
    } finally {
      setIsLoadingMore(false);
    }
  }, [fetchPostsPage, isLoading, isLoadingMore, pageInfo.hasNextPage, pageInfo.page]);

  const loadComments = useCallback(
    async (postId, { force = false } = {}) => {
      if (!postId || !isGuid(postId)) return [];
      if (!force && commentsByPost[postId]) return commentsByPost[postId];

      setCommentLoading((c) => ({ ...c, [postId]: true }));
      setCommentErrors((c) => ({ ...c, [postId]: null }));
      try {
        const res = await getPostCommentsRequest(postId, { page: 1, pageSize: 50 }, { token });
        const items = Array.isArray(res?.items) ? res.items : [];
        setCommentsByPost((c) => ({ ...c, [postId]: items }));
        return items;
      } catch (err) {
        setCommentErrors((c) => ({ ...c, [postId]: extractPostError(err) }));
        throw err;
      } finally {
        setCommentLoading((c) => ({ ...c, [postId]: false }));
      }
    },
    [commentsByPost, token],
  );

  const loadPost = useCallback(
    async (postId) => {
      if (!postId || !isGuid(postId)) {
        throw new ApiError({ status: 400, code: "badRequest", message: "Invalid post ID." });
      }

      const postDto = await getPostByIdRequest(postId, { token });
      setRawPosts((current) => mergeUniqueById(current, [postDto]));

      const [commentsRes, likesRes, pollRes] = await Promise.all([
        getPostCommentsRequest(postId, { page: 1, pageSize: 50 }, { token }).catch(() => null),
        token && currentUserId ? getPostLikesRequest(postId, { token }).catch(() => null) : Promise.resolve(null),
        getPostPollRequest(postId, { token }).catch((err) => {
          if (err instanceof ApiError && err.status === 404) return null;
          return null;
        }),
      ]);

      if (commentsRes?.items) {
        setCommentsByPost((c) => ({ ...c, [postId]: commentsRes.items }));
      }

      if (likesRes?.users && currentUserId) {
        const isLiked = likesRes.users.some((u) => u.userId === currentUserId);
        setLikedPostIds((prev) => {
          const next = new Set(prev);
          if (isLiked) next.add(postId);
          else next.delete(postId);
          return next;
        });
      }

      if (pollRes) {
        setPollByPost((p) => ({ ...p, [postId]: pollRes }));
      }

      return postDto;
    },
    [currentUserId, token],
  );

  const isCreatingPostRef = useRef(false);

  const addPost = useCallback(
    async ({ text, file, poll, achievement, type = "Post", communityId = null, branchId = null, tags = [] }) => {
      if (isCreatingPostRef.current) {
        return null;
      }

      if (Array.isArray(poll) && poll.length > 0) {
        throw new ApiError({
          status: 400,
          code: "unsupportedFeature",
          message: "studyApp.composer.pollUnsupported",
        });
      }

      if (section === "Community" && !isGuid(communityId)) {
        throw new ApiError({
          status: 400,
          code: "badRequest",
          message: "studyApp.composer.communityRequired",
        });
      }

      isCreatingPostRef.current = true;
      try {
        let mediaIds = null;
        if (file) {
          const validationError = validatePostAttachmentFile(file);
          if (validationError) {
            const messageKey =
              validationError === "empty"
                ? "studyApp.composer.mediaEmpty"
                : validationError === "tooLarge"
                  ? "studyApp.composer.mediaTooLarge"
                  : "studyApp.composer.mediaInvalidType";
            throw new ApiError({
              status: 400,
              code: "invalidMedia",
              message: messageKey,
            });
          }

          const uploaded = await uploadPostAttachmentRequest(file, { token });
          if (!uploaded?.id) {
            throw new ApiError({
              status: 500,
              code: "uploadFailed",
              message: "studyApp.composer.mediaUploadFailed",
            });
          }
          mediaIds = [uploaded.id];
        }

        const mergedTags = extractHashtags(text, tags);
        const created = await createPostRequest(
          {
            section,
            type: toBackendType(type),
            communityId: section === "Community" ? communityId : null,
            branchId: section === "Community" && isGuid(branchId) ? branchId : null,
            text,
            tags: mergedTags,
            mediaIds,
            achievementMinutes: achievement?.minutes ?? null,
            achievementTask: achievement?.task ?? null,
            achievementStreak: achievement?.streak ?? null,
          },
          { token },
        );

        setRawPosts((current) => mergeUniqueById(current, [created], { prepend: true }));
        return created;
      } finally {
        isCreatingPostRef.current = false;
      }
    },
    [section, token],
  );

  const editPost = useCallback(
    async (postId, text) => {
      const updated = await updatePostRequest(
        postId,
        { text, tags: extractHashtags(text) },
        { token },
      );
      setRawPosts((current) => current.map((item) => (item.id === postId ? updated : item)));
      return updated;
    },
    [token],
  );

  const deletePost = useCallback(
    async (postId) => {
      await deletePostRequest(postId, { token });
      setRawPosts((current) => current.filter((item) => item.id !== postId));
      setSavedRawPosts((current) => current.filter((item) => item.postId !== postId));
      setCommentsByPost((current) => {
        if (!current[postId]) return current;
        const next = { ...current };
        delete next[postId];
        return next;
      });
    },
    [token],
  );

  const toggleLike = useCallback(
    async (postId) => {
      const result = await togglePostLikeRequest(postId, { token });
      setLikedPostIds((prev) => {
        const next = new Set(prev);
        if (result.isLiked) next.add(postId);
        else next.delete(postId);
        return next;
      });
      setRawPosts((current) =>
        current.map((item) => (item.id === postId ? { ...item, likeCount: result.likeCount } : item)),
      );
      setSavedRawPosts((current) =>
        current.map((item) => (item.postId === postId ? { ...item, likeCount: result.likeCount } : item)),
      );
      return result;
    },
    [token],
  );

  const toggleSave = useCallback(
    async (postId) => {
      const result = await togglePostSaveRequest(postId, { token });
      setSavedPostIds((prev) => {
        const next = new Set(prev);
        if (result.isSaved) next.add(postId);
        else next.delete(postId);
        return next;
      });
      setRawPosts((current) =>
        current.map((item) => (item.id === postId ? { ...item, saveCount: result.saveCount } : item)),
      );
      if (!result.isSaved) {
        setSavedRawPosts((current) => current.filter((item) => item.postId !== postId));
      } else {
        getSavedPostsRequest({ page: 1, pageSize: 50 }, { token })
          .then((res) => {
            if (res?.items) setSavedRawPosts(res.items);
          })
          .catch(() => {});
      }
      return result;
    },
    [token],
  );

  const addComment = useCallback(
    async (postId, text, reply) => {
      const created = await addCommentRequest(
        postId,
        {
          text,
          parentCommentId: reply?.parentId ?? null,
          replyToHandle: reply?.handle ?? null,
        },
        { token },
      );

      setCommentsByPost((current) => ({
        ...current,
        [postId]: [...(current[postId] ?? []), created],
      }));
      setRawPosts((current) =>
        current.map((item) =>
          item.id === postId ? { ...item, commentCount: (item.commentCount ?? 0) + 1 } : item,
        ),
      );
      return created;
    },
    [token],
  );

  const editComment = useCallback(
    async (postId, commentId, text) => {
      const updated = await updateCommentRequest(commentId, { text }, { token });
      setCommentsByPost((current) => ({
        ...current,
        [postId]: (current[postId] ?? []).map((c) => (c.id === commentId ? updated : c)),
      }));
      return updated;
    },
    [token],
  );

  const deleteComment = useCallback(
    async (postId, commentId) => {
      await deleteCommentRequest(commentId, { token });
      setCommentsByPost((current) => {
        const existing = current[postId] ?? [];
        const removedCount = existing.filter((c) => c.id === commentId || c.parentCommentId === commentId).length;
        setRawPosts((posts) =>
          posts.map((p) =>
            p.id === postId ? { ...p, commentCount: Math.max(0, (p.commentCount ?? removedCount) - removedCount) } : p,
          ),
        );
        return {
          ...current,
          [postId]: existing.filter((c) => c.id !== commentId && c.parentCommentId !== commentId),
        };
      });
    },
    [token],
  );

  const toggleCommentLike = useCallback(
    async (commentId) => {
      const result = await toggleCommentLikeRequest(commentId, { token });
      setLikedCommentIds((prev) => {
        const next = new Set(prev);
        if (result.isLiked) next.add(commentId);
        else next.delete(commentId);
        return next;
      });
      setCommentsByPost((current) => {
        const next = {};
        for (const [postId, list] of Object.entries(current)) {
          next[postId] = list.map((c) => (c.id === commentId ? { ...c, likeCount: result.likeCount } : c));
        }
        return next;
      });
      return result;
    },
    [token],
  );

  const vote = useCallback(
    async (postId, optionId) => {
      let poll = pollByPostRef.current[postId];
      if (!poll) {
        poll = await getPostPollRequest(postId, { token });
      }
      const updatedPoll = await votePollRequest(poll.pollId, { optionId }, { token });
      setPollByPost((current) => ({ ...current, [postId]: updatedPoll }));
      return updatedPoll;
    },
    [token],
  );

  const retractVote = useCallback(
    async (postId) => {
      const poll = pollByPostRef.current[postId];
      if (!poll?.pollId) return null;
      await retractPollVoteRequest(poll.pollId, { token });
      const refreshed = await getPostPollRequest(postId, { token });
      setPollByPost((current) => ({ ...current, [postId]: refreshed }));
      return refreshed;
    },
    [token],
  );

  const posts = useMemo(
    () =>
      rawPosts.map((dto) =>
        mapPostResponse(dto, {
          currentUserId,
          likedPostIds,
          savedPostIds,
          commentsByPost,
          pollByPost,
          likedCommentIds,
        }),
      ),
    [rawPosts, currentUserId, likedPostIds, savedPostIds, commentsByPost, pollByPost, likedCommentIds],
  );

  const savedPosts = useMemo(
    () =>
      savedRawPosts.map((dto) =>
        mapPostResponse(dto, {
          currentUserId,
          likedPostIds,
          savedPostIds,
          commentsByPost,
          pollByPost,
          likedCommentIds,
        }),
      ),
    [savedRawPosts, currentUserId, likedPostIds, savedPostIds, commentsByPost, pollByPost, likedCommentIds],
  );

  return {
    posts,
    savedPosts,
    query,
    setQuery,
    isLoading,
    isLoadingMore,
    hasNextPage: pageInfo.hasNextPage,
    error,
    commentLoading,
    commentErrors,
    reload,
    loadMore,
    loadPost,
    loadComments,
    addPost,
    editPost,
    deletePost,
    toggleLike,
    toggleSave,
    addComment,
    editComment,
    deleteComment,
    toggleCommentLike,
    vote,
    retractVote,
  };
}
