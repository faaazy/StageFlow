import { cleanup, screen } from "@testing-library/react";
import { afterEach, describe, expect, test } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router-dom";
import { AppLayout } from "./AppLayout";
import { AuthProvider } from "../auth/AuthContext";
import { ThemeProvider } from "../theme/ThemeContext";
import { renderWithQueryClient } from "../test/test-utils";

afterEach(() => cleanup());
afterEach(() => localStorage.clear());

describe("AppLayout", () => {
  test("renders the brand and nested page", () => {
    const router = createMemoryRouter(
      [
        {
          path: "/",
          element: <AppLayout />,
          children: [
            {
              path: "schedule",
              element: <h1>Schedule test content</h1>,
            },
          ],
        },
      ],
      { initialEntries: ["/schedule"] },
    );

    renderWithQueryClient(
      <AuthProvider>
        <ThemeProvider>
          <RouterProvider router={router} />
        </ThemeProvider>
      </AuthProvider>,
    );

    expect(
      screen.getByText("StageFlow · Festival Operations Platform"),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("heading", { name: "Schedule test content" }),
    ).toBeInTheDocument();
  });
});
