import { cleanup, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, test, vi } from "vitest";
import { getPublicFestivals } from "../api/publicFestivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { PublicFestivalsPage } from "./PublicFestivalsPage";

vi.mock("../api/publicFestivalsApi", () => ({
  getPublicFestivals: vi.fn(),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

function renderPage() {
  renderWithQueryClient(
    <MemoryRouter>
      <PublicFestivalsPage />
    </MemoryRouter>,
  );
}

describe("PublicFestivalsPage", () => {
  test("shows an empty state when nothing is on sale", async () => {
    vi.mocked(getPublicFestivals).mockResolvedValue([]);

    renderPage();

    expect(
      await screen.findByText("No festivals on sale yet."),
    ).toBeInTheDocument();
  });

  test("shows an error when loading fails", async () => {
    vi.mocked(getPublicFestivals).mockRejectedValue(
      new Error("Failed to load festivals"),
    );

    renderPage();

    expect(
      await screen.findByText("Failed to load festivals"),
    ).toBeInTheDocument();
  });

  test("links to the festival and shows the date in its time zone", async () => {
    vi.mocked(getPublicFestivals).mockResolvedValue([
      {
        id: "festival-1",
        name: "Summer Fest",
        description: null,
        location: "Tallinn",
        startDate: "2027-07-01T22:00:00Z",
        endDate: "2027-07-03T20:00:00Z",
        timeZone: "Europe/Tallinn",
      },
    ]);

    renderPage();

    expect(
      await screen.findByRole("link", { name: "Summer Fest" }),
    ).toHaveAttribute("href", "/festivals/festival-1");
    expect(screen.getByText(/Tallinn · 02\/07\/2027/)).toBeInTheDocument();
  });
});
