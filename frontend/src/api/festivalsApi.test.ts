import { afterEach, beforeEach, describe, expect, test, vi } from "vitest";
import { deleteFestival } from "./festivalsApi";

const fetchMock = vi.fn();

beforeEach(() => {
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  fetchMock.mockReset();
  vi.unstubAllGlobals();
});

describe("deleteFestival", () => {
  test("sends DELETE to the festival url and resolves on 204", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }));

    await expect(deleteFestival("abc")).resolves.toBeUndefined();

    const [url, options] = fetchMock.mock.calls[0];
    expect(String(url)).toMatch(/\/festivals\/abc$/);
    expect(options.method).toBe("DELETE");
  });

  test("throws the server message on 409", async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify("Only draft festivals can be deleted"), {
        status: 409,
        headers: { "Content-Type": "application/json" },
      }),
    );

    await expect(deleteFestival("abc")).rejects.toThrow(
      "Only draft festivals can be deleted",
    );
  });

  test("throws 'Festival not found' on 404", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }));

    await expect(deleteFestival("abc")).rejects.toThrow("Festival not found");
  });

  test("throws a generic error on other failures", async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 500 }));

    await expect(deleteFestival("abc")).rejects.toThrow("Failed to delete festival");
  });
});
