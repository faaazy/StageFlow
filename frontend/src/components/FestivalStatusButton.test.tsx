import { cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, test, vi } from "vitest";
import { changeFestivalStatus, type Festival } from "../api/festivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { FestivalStatusButton } from "./FestivalStatusButton";

vi.mock("../api/festivalsApi", () => ({
  changeFestivalStatus: vi.fn(),
}));

const festival: Festival = {
  id: "festival-1",
  organizerId: "user-1",
  status: "Draft",
  name: "Summer Fest",
  description: null,
  location: "Tallinn",
  startDate: "2027-06-30T21:00:00.000Z",
  endDate: "2027-07-03T20:59:59.000Z",
  timeZone: "Europe/Tallinn",
};

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("FestivalStatusButton", () => {
  test("moves the festival to the next status", async () => {
    const user = userEvent.setup();
    vi.mocked(changeFestivalStatus).mockResolvedValue({
      ...festival,
      status: "Published",
    });
    renderWithQueryClient(<FestivalStatusButton festival={festival} />);

    await user.click(
      screen.getByRole("button", { name: "Move to Published" }),
    );

    expect(changeFestivalStatus).toHaveBeenCalledWith("festival-1", "Published");
  });

  test.each(["Finished", "Cancelled"] as const)(
    "is not rendered for a %s festival",
    (status) => {
      renderWithQueryClient(
        <FestivalStatusButton festival={{ ...festival, status }} />,
      );

      expect(screen.queryByRole("button")).not.toBeInTheDocument();
    },
  );

  test("shows the error message from the server", async () => {
    const user = userEvent.setup();
    vi.mocked(changeFestivalStatus).mockRejectedValue(
      new Error("Cannot change festival status"),
    );
    renderWithQueryClient(<FestivalStatusButton festival={festival} />);

    await user.click(
      screen.getByRole("button", { name: "Move to Published" }),
    );

    expect(
      await screen.findByText("Cannot change festival status"),
    ).toBeInTheDocument();
  });
});
