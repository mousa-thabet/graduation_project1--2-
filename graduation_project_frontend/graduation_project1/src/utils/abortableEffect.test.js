import assert from "node:assert/strict";
import test from "node:test";
import { runAbortableEffect } from "./abortableEffect.js";

function flushMicrotasks() {
  return new Promise((resolve) => setTimeout(resolve, 10));
}

test("StrictMode mount-cleanup-remount issues only one request without aborting the first mount", async () => {
  let startCount = 0;
  let abortedSignals = 0;
  let successCount = 0;
  let errorCount = 0;

  // Mount 1 (simulated StrictMode)
  const cleanup1 = runAbortableEffect(
    (signal) => {
      startCount += 1;
      signal.addEventListener("abort", () => {
        abortedSignals += 1;
      });
      return Promise.resolve({ items: ["post-1"] });
    },
    {
      onSuccess() {
        successCount += 1;
      },
      onError() {
        errorCount += 1;
      },
    },
  );

  // StrictMode immediate cleanup before microtask executes
  cleanup1();

  // Mount 2 (StrictMode remount)
  const cleanup2 = runAbortableEffect(
    (signal) => {
      startCount += 1;
      signal.addEventListener("abort", () => {
        abortedSignals += 1;
      });
      return Promise.resolve({ items: ["post-1"] });
    },
    {
      onSuccess(res) {
        assert.deepEqual(res, { items: ["post-1"] });
        successCount += 1;
      },
      onError() {
        errorCount += 1;
      },
    },
  );

  await flushMicrotasks();

  assert.equal(startCount, 1);
  assert.equal(abortedSignals, 0);
  assert.equal(successCount, 1);
  assert.equal(errorCount, 0);

  cleanup2();
});

test("Real unmount while request is in flight aborts signal and ignores abort error", async () => {
  let capturedSignal = null;
  let successCount = 0;
  let errorCount = 0;
  let rejectInFlight = null;

  const cleanup = runAbortableEffect(
    (signal) => {
      capturedSignal = signal;
      return new Promise((_, reject) => {
        rejectInFlight = reject;
      });
    },
    {
      onSuccess() {
        successCount += 1;
      },
      onError() {
        errorCount += 1;
      },
    },
  );

  await flushMicrotasks();
  assert.ok(capturedSignal);
  assert.equal(capturedSignal.aborted, false);

  // User navigates away while HTTP request is in flight
  cleanup();
  assert.equal(capturedSignal.aborted, true);

  rejectInFlight(Object.assign(new Error("Request aborted."), { name: "AbortError" }));
  await flushMicrotasks();

  assert.equal(successCount, 0);
  assert.equal(errorCount, 0);
});

test("Genuine request error still triggers onError when signal is not aborted", async () => {
  let capturedSignal = null;
  let capturedError = null;

  const cleanup = runAbortableEffect(
    (signal) => {
      capturedSignal = signal;
      return Promise.reject(new Error("Server error 500"));
    },
    {
      onError(err) {
        capturedError = err;
      },
    },
  );

  await flushMicrotasks();

  assert.equal(capturedSignal?.aborted, false);
  assert.equal(capturedError?.message, "Server error 500");

  cleanup();
});
