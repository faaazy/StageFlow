import { create } from "zustand";

export const themeStorageKey = "stageflow-theme";

type ThemeState = {
  isDark: boolean;
  toggleTheme: () => void;
};

export const useThemeStore = create<ThemeState>()((set) => ({
  isDark: document.documentElement.classList.contains("dark"),
  toggleTheme: () => {
    const nextIsDark = !document.documentElement.classList.contains("dark");

    document.documentElement.classList.toggle("dark", nextIsDark);

    set({ isDark: nextIsDark });

    try {
      localStorage.setItem(themeStorageKey, nextIsDark ? "dark" : "light");
    } catch {
      return;
    }
  },
}));
