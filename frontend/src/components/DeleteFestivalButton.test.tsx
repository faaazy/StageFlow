import { cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, test, vi } from "vitest";
import { deleteFestival, type Festival } from "../api/festivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { DeleteFestivalButton } from "./DeleteFestivalButton";

vi.mock("../api/festivalsApi", () => ({
  deleteFestival: vi.fn(),
}));

const draftFestival: Festival = {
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
  vi.restoreAllMocks();
  vi.clearAllMocks();
});

describe("DeleteFestivalButton", () => {
  test("is not rendered for a festival that is not a draft", () => {
    renderWithQueryClient(
      <DeleteFestivalButton festival={{ ...draftFestival, status: "Published" }} />,
    );

    expect(screen.queryByRole("button", { name: "Delete" })).not.toBeInTheDocument();
  });

  test("does not call the API when the user cancels the confirmation", async () => {
    const user = userEvent.setup();
    const confirmSpy = vi.spyOn(window, "confirm").mockReturnValue(false);
    renderWithQueryClient(<DeleteFestivalButton festival={draftFestival} />);

    await user.click(screen.getByRole("button", { name: "Delete" }));

    expect(confirmSpy).toHaveBeenCalledWith(expect.stringContaining("Summer Fest"));
    expect(deleteFestival).not.toHaveBeenCalled();
  });

  test("deletes the festival after the user confirms", async () => {
    const user = userEvent.setup();
    vi.spyOn(window, "confirm").mockReturnValue(true);
    vi.mocked(deleteFestival).mockResolvedValue(undefined);
    renderWithQueryClient(<DeleteFestivalButton festival={draftFestival} />);

    await user.click(screen.getByRole("button", { name: "Delete" }));

    expect(deleteFestival).toHaveBeenCalledTimes(1);
    expect(vi.mocked(deleteFestival).mock.calls[0][0]).toBe("festival-1");
  });

  test("disables the button while the request is in progress", async () => {
    const user = userEvent.setup();
    vi.spyOn(window, "confirm").mockReturnValue(true);
    vi.mocked(deleteFestival).mockReturnValue(new Promise(() => {}));
    renderWithQueryClient(<DeleteFestivalButton festival={draftFestival} />);

    await user.click(screen.getByRole("button", { name: "Delete" }));

    expect(await screen.findByRole("button", { name: "Delete" })).toBeDisabled();
  });

  test("shows the error message when deletion fails", async () => {
    const user = userEvent.setup();
    vi.spyOn(window, "confirm").mockReturnValue(true);
    vi.mocked(deleteFestival).mockRejectedValue(
      new Error("Only draft festivals can be deleted"),
    );
    renderWithQueryClient(<DeleteFestivalButton festival={draftFestival} />);

    await user.click(screen.getByRole("button", { name: "Delete" }));

    expect(
      await screen.findByText("Only draft festivals can be deleted"),
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Delete" })).toBeEnabled();
  });
});
