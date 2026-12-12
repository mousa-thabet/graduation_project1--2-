import assert from "node:assert/strict";
import test from "node:test";
import { ApiError, apiRequest, getApiBaseUrl } from "./client.js";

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
