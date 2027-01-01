import { cleanup, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, test, vi } from "vitest";
import {
  getPublicFestival,
  getPublicTicketTypes,
} from "../api/publicFestivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { PublicFestivalPage } from "./PublicFestivalPage";

vi.mock("../api/publicFestivalsApi", () => ({
  getPublicFestival: vi.fn(),
  getPublicTicketTypes: vi.fn(),
}));

function renderPage() {
  renderWithQueryClient(
    <MemoryRouter initialEntries={["/festivals/festival-1"]}>
      <Routes>
        <Route path="/festivals/:festivalId" element={<PublicFestivalPage />} />
      </Routes>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  vi.mocked(getPublicFestival).mockResolvedValue({
    id: "festival-1",
    name: "Summer Fest",
    description: "Three days of music",
    location: "Tallinn",
    startDate: "2027-07-01T10:00:00Z",
    endDate: "2027-07-03T20:00:00Z",
    timeZone: "Europe/Tallinn",
  });
});

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("PublicFestivalPage", () => {
  test("shows the festival and its ticket types", async () => {
    vi.mocked(getPublicTicketTypes).mockResolvedValue([
      { id: "type-1", name: "VIP", price: 120, available: 7 },
      { id: "type-2", name: "Standard", price: 25.5, available: 0 },
    ]);

    renderPage();

    expect(
      await screen.findByRole("heading", { name: "Summer Fest" }),
    ).toBeInTheDocument();
    expect(await screen.findByText("7 left")).toBeInTheDocument();
    expect(screen.getByText("120.00")).toBeInTheDocument();
    expect(screen.getByText("Sold out")).toBeInTheDocument();
    expect(getPublicFestival).toHaveBeenCalledWith("festival-1");
    expect(getPublicTicketTypes).toHaveBeenCalledWith("festival-1");
  });

  test("shows an error when ticket types fail to load", async () => {
    vi.mocked(getPublicTicketTypes).mockRejectedValue(
      new Error("Failed to load ticket types"),
    );

    renderPage();

    expect(
      await screen.findByText("Failed to load ticket types"),
    ).toBeInTheDocument();
  });
});
