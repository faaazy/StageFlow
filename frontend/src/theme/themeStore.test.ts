import { afterEach, beforeEach, describe, expect, test, vi } from "vitest";
import { themeStorageKey, useThemeStore } from "./themeStore";

function setTheme(isDark: boolean) {
  document.documentElement.classList.toggle("dark", isDark);
  useThemeStore.setState({ isDark });
}

beforeEach(() => {
  setTheme(false);
  localStorage.clear();
});

afterEach(() => {
  vi.restoreAllMocks();
});

describe("themeStore", () => {
  test("switches to dark: updates state, <html> class and localStorage", () => {
    useThemeStore.getState().toggleTheme();

    expect(useThemeStore.getState().isDark).toBe(true);
    expect(document.documentElement.classList.contains("dark")).toBe(true);
    expect(localStorage.getItem(themeStorageKey)).toBe("dark");
  });

  test("switches back to light", () => {
    setTheme(true);

    useThemeStore.getState().toggleTheme();

    expect(useThemeStore.getState().isDark).toBe(false);
    expect(document.documentElement.classList.contains("dark")).toBe(false);
    expect(localStorage.getItem(themeStorageKey)).toBe("light");
  });

  test("still toggles when localStorage is unavailable", () => {
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("blocked");
    });

    expect(() => useThemeStore.getState().toggleTheme()).not.toThrow();
    expect(useThemeStore.getState().isDark).toBe(true);
    expect(document.documentElement.classList.contains("dark")).toBe(true);
  });
});
