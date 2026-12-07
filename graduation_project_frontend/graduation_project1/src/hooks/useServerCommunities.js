import { useCallback, useEffect, useState } from "react";
import { getCommunitiesRequest, getCommunityBranchesRequest } from "../api/communities.js";
import { isGuid } from "../api/media.js";
import { extractPostError } from "../api/postErrors.js";
import { getPostsRequest } from "../api/posts.js";
import { useAuth } from "./useAuth.js";

/**
 * جلب قائمة المجتمعات الحقيقية وفروعها من Backend لاستخدام GUIDs الصحيحة عند النشر والفلترة.
 */
export function useServerCommunities() {
  const { token } = useAuth();
  const [communities, setCommunities] = useState([]);
  const [branchesByCommunity, setBranchesByCommunity] = useState({});
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    getCommunitiesRequest({ token, signal: controller.signal })
      .then((list) => {
        if (controller.signal.aborted) return;
        setCommunities(Array.isArray(list) ? list : []);
        setIsLoading(false);
      })
      .catch((err) => {
        if (controller.signal.aborted) return;
        setCommunities([]);
        setError(extractPostError(err));
        setIsLoading(false);
      });

    return () => controller.abort();
  }, [token]);

  const loadBranches = useCallback(
    async (communityId) => {
      if (!communityId || !isGuid(communityId)) return [];
      if (branchesByCommunity[communityId]) return branchesByCommunity[communityId];
      const list = await getCommunityBranchesRequest(communityId, { token });
      const items = Array.isArray(list) ? list : [];
      setBranchesByCommunity((current) => ({ ...current, [communityId]: items }));
      return items;
    },
    [branchesByCommunity, token],
  );

  return {
    communities,
    branchesByCommunity,
    isLoading,
    error,
    loadBranches,
  };
}

/**
 * جلب منشورات مستخدم معيّن عبر GET /api/posts?authorId=...&section=...
 */
export function useAuthorPosts(authorId, section) {
  const { token } = useAuth();
  const [items, setItems] = useState([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!authorId || !isGuid(authorId)) {
      setItems([]);
      setIsLoading(false);
      setError(null);
      return undefined;
    }

    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    getPostsRequest({ authorId, section, page: 1, pageSize: 50 }, { token, signal: controller.signal })
      .then((res) => {
        if (controller.signal.aborted) return;
        setItems(Array.isArray(res?.items) ? res.items : []);
        setIsLoading(false);
      })
      .catch((err) => {
        if (controller.signal.aborted) return;
        setItems([]);
        setError(extractPostError(err));
        setIsLoading(false);
      });

    return () => controller.abort();
  }, [authorId, section, token]);

  return { items, isLoading, error };
}
