import { afterEach, beforeEach, describe, expect, test, vi } from "vitest";
import { apiFetch, setUnauthorizedHandler } from "./apiClient";
import { clearToken, setToken } from "../auth/tokenStorage";

const fetchMock = vi.fn();

beforeEach(() => {
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  clearToken();
  setUnauthorizedHandler(null);
  fetchMock.mockReset();
  vi.unstubAllGlobals();
});

describe("apiFetch", () => {
  test("adds the Bearer token when a token is stored", async () => {
    setToken("abc");
    fetchMock.mockResolvedValue(new Response(null, { status: 200 }));

    await apiFetch("/festivals/mine");

    const headers = fetchMock.mock.calls[0][1].headers as Headers;
    expect(headers.get("Authorization")).toBe("Bearer abc");
  });

  test("does not send Authorization without a token", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 200 }));

    await apiFetch("/festivals/mine");

    const headers = fetchMock.mock.calls[0][1].headers as Headers;
    expect(headers.has("Authorization")).toBe(false);
  });

  test("calls the unauthorized handler on 401 when a token was sent", async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    setToken("expired");
    fetchMock.mockResolvedValue(new Response(null, { status: 401 }));

    await apiFetch("/festivals/mine");

    expect(handler).toHaveBeenCalledTimes(1);
  });

  test("does not call the handler on 401 without a token (e.g. wrong login)", async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    fetchMock.mockResolvedValue(new Response(null, { status: 401 }));

    await apiFetch("/auth/login");

    expect(handler).not.toHaveBeenCalled();
  });
});
