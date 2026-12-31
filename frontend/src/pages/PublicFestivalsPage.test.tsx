import { cleanup, screen } from "@testing-library/react";
import { afterEach, describe, expect, test, vi } from "vitest";
import { getPublicFestivals } from "../api/publicFestivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { PublicFestivalsPage } from "./PublicFestivalsPage";

vi.mock("../api/publicFestivalsApi", () => ({
  getPublicFestivals: vi.fn(),
}));

afterEach(() => cleanup());

describe("PublicFestivalsPage", () => {
  test("shows an empty state when nothing is on sale", async () => {
    vi.mocked(getPublicFestivals).mockResolvedValue([]);

    renderWithQueryClient(<PublicFestivalsPage />);

    expect(
      await screen.findByText("No festivals on sale yet."),
    ).toBeInTheDocument();
  });

  test("shows an error when loading fails", async () => {
    vi.mocked(getPublicFestivals).mockRejectedValue(
      new Error("Failed to load festivals"),
    );

    renderWithQueryClient(<PublicFestivalsPage />);

    expect(
      await screen.findByText("Failed to load festivals"),
    ).toBeInTheDocument();
  });

  test("shows the start date in the festival time zone", async () => {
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

    renderWithQueryClient(<PublicFestivalsPage />);

    expect(await screen.findByText("Summer Fest")).toBeInTheDocument();
    expect(screen.getByText(/Tallinn · 02\/07\/2027/)).toBeInTheDocument();
  });
});
