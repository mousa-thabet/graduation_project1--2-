import assert from "node:assert/strict";
import test from "node:test";
import { ApiError, apiRequest, getApiBaseUrl } from "./client.js";
import { MEDIA_UPLOAD_TIMEOUT_MS, uploadMediaRequest } from "./media.js";

test("apiRequest supports same-origin '/' baseUrl and preserves Authorization Bearer header", async (t) => {
  const originalFetch = globalThis.fetch;
  t.after(() => {
    globalThis.fetch = originalFetch;
    delete globalThis.window;
  });

  let capturedUrl = null;
  let capturedHeaders = null;
  globalThis.fetch = async (url, options) => {
    capturedUrl = url;
    capturedHeaders = options.headers;
    return new Response(JSON.stringify({ ok: true }), {
      status: 200,
      headers: { "content-type": "application/json" },
    });
  };

  globalThis.window = {
    location: { protocol: "https:" },
    __AREATK_CONFIG__: { apiBaseUrl: "/" },
  };

  assert.equal(getApiBaseUrl(), "");
  const data = await apiRequest("/api/auth/me", { token: "jwt-token-123" });
  assert.deepEqual(data, { ok: true });
  assert.equal(capturedUrl, "/api/auth/me");
  assert.equal(capturedHeaders.Authorization, "Bearer jwt-token-123");
});

test("Mixed content guard upgrades non-loopback http API URL to https when frontend is on https", (t) => {
  t.after(() => {
    delete globalThis.window;
  });

  globalThis.window = {
    location: { protocol: "https:" },
    __AREATK_CONFIG__: { apiBaseUrl: "http://areatk-api.runasp.net/" },
  };

  assert.equal(getApiBaseUrl(), "https://areatk-api.runasp.net");

  globalThis.window.__AREATK_CONFIG__.apiBaseUrl = "http://localhost:5190";
  assert.equal(getApiBaseUrl(), "http://localhost:5190");
});

test("apiRequest throws missingBaseUrl when API base URL is unset", async (t) => {
  t.after(() => {
    delete globalThis.window;
  });

  globalThis.window = {
    location: { protocol: "http:" },
    __AREATK_CONFIG__: {},
  };

  await assert.rejects(
    () => apiRequest("/api/courses", { baseUrl: "" }),
    (err) => err instanceof ApiError && err.code === "missingBaseUrl",
  );
});

test("apiRequest defaults timeout to 15000ms and respects custom timeoutMs", async (t) => {
  const originalFetch = globalThis.fetch;
  const originalSetTimeout = globalThis.setTimeout;
  t.after(() => {
    globalThis.fetch = originalFetch;
    globalThis.setTimeout = originalSetTimeout;
    delete globalThis.window;
  });

  const capturedDelays = [];
  globalThis.setTimeout = (fn, delay, ...args) => {
    capturedDelays.push(delay);
    return originalSetTimeout(fn, delay, ...args);
  };
  globalThis.fetch = async () =>
    new Response(JSON.stringify({ ok: true }), {
      status: 200,
      headers: { "content-type": "application/json" },
    });

  globalThis.window = {
    location: { protocol: "http:" },
    __AREATK_CONFIG__: { apiBaseUrl: "/" },
  };

  await apiRequest("/api/posts");
  assert.equal(capturedDelays.at(-1), 15000);

  await apiRequest("/api/posts", { timeoutMs: 45000 });
  assert.equal(capturedDelays.at(-1), 45000);
});

test("apiRequest aborts with timeout error when custom timeoutMs elapses", async (t) => {
  const originalFetch = globalThis.fetch;
  t.after(() => {
    globalThis.fetch = originalFetch;
    delete globalThis.window;
  });

  globalThis.fetch = async (_url, { signal }) =>
    new Promise((_resolve, reject) => {
      signal.addEventListener("abort", () => {
        const abortErr = new Error("aborted");
        abortErr.name = "AbortError";
        reject(abortErr);
      });
    });

  globalThis.window = {
    location: { protocol: "http:" },
    __AREATK_CONFIG__: { apiBaseUrl: "/" },
  };

  await assert.rejects(
    () => apiRequest("/api/posts", { timeoutMs: 25 }),
    (err) => err instanceof ApiError && err.code === "timeout",
  );
});

test("uploadMediaRequest uses 120000ms timeout without setting Content-Type header manually", async (t) => {
  const originalFetch = globalThis.fetch;
  const originalSetTimeout = globalThis.setTimeout;
  t.after(() => {
    globalThis.fetch = originalFetch;
    globalThis.setTimeout = originalSetTimeout;
    delete globalThis.window;
  });

  const capturedDelays = [];
  let capturedHeaders = null;
  let capturedBody = null;
  globalThis.setTimeout = (fn, delay, ...args) => {
    capturedDelays.push(delay);
    return originalSetTimeout(fn, delay, ...args);
  };
  globalThis.fetch = async (_url, options) => {
    capturedHeaders = options.headers;
    capturedBody = options.body;
    return new Response(JSON.stringify({ id: "media-1" }), {
      status: 201,
      headers: { "content-type": "application/json" },
    });
  };

  globalThis.window = {
    location: { protocol: "http:" },
    __AREATK_CONFIG__: { apiBaseUrl: "/" },
  };

  const file = new Blob(["image-bytes"], { type: "image/png" });
  await uploadMediaRequest({ file, purpose: "Avatar" }, { token: "jwt-token-123" });

  assert.equal(MEDIA_UPLOAD_TIMEOUT_MS, 120000);
  assert.equal(capturedDelays.at(-1), 120000);
  assert.equal(capturedHeaders["Content-Type"], undefined);
  assert.ok(capturedBody instanceof FormData);
});
