import { cleanup, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, test, vi } from "vitest";
import { createFestival } from "../api/festivalsApi";
import { renderWithQueryClient } from "../test/test-utils";
import { CreateFestivalForm } from "./CreateFestivalForm";

vi.mock("../api/festivalsApi", () => ({
  createFestival: vi.fn(),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

async function fillValidForm(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText("Name"), "Summer Fest");
  await user.type(screen.getByLabelText("Location"), "Tallinn");
  await user.type(screen.getByLabelText("Start date"), "2027-07-01");
  await user.type(screen.getByLabelText("End date"), "2027-07-03");
}

describe("CreateFestivalForm", () => {
  test("shows validation errors and does not call the API for an empty form", async () => {
    const user = userEvent.setup();
    renderWithQueryClient(<CreateFestivalForm />);

    await user.click(screen.getByRole("button", { name: "Create" }));

    expect(await screen.findByText("Name is required")).toBeInTheDocument();
    expect(screen.getByText("Location is required")).toBeInTheDocument();
    expect(screen.getByText("Start date is required")).toBeInTheDocument();
    expect(screen.getByText("End date is required")).toBeInTheDocument();
    expect(createFestival).not.toHaveBeenCalled();
  });

  test("rejects an end date that is before the start date", async () => {
    const user = userEvent.setup();
    renderWithQueryClient(<CreateFestivalForm />);

    await fillValidForm(user);
    await user.clear(screen.getByLabelText("End date"));
    await user.type(screen.getByLabelText("End date"), "2027-06-01");
    await user.click(screen.getByRole("button", { name: "Create" }));

    expect(
      await screen.findByText("End date must not be before start date"),
    ).toBeInTheDocument();
    expect(createFestival).not.toHaveBeenCalled();
  });

  test("rejects an unknown time zone", async () => {
    const user = userEvent.setup();
    renderWithQueryClient(<CreateFestivalForm />);

    await fillValidForm(user);
    await user.clear(screen.getByLabelText("Time Zone"));
    await user.type(screen.getByLabelText("Time Zone"), "Mars/Olympus");
    await user.click(screen.getByRole("button", { name: "Create" }));

    expect(await screen.findByText("Unknown time zone")).toBeInTheDocument();
    expect(createFestival).not.toHaveBeenCalled();
  });

  test("submits a valid form with dates converted to UTC and resets it", async () => {
    const user = userEvent.setup();
    vi.mocked(createFestival).mockResolvedValue(undefined as never);
    renderWithQueryClient(<CreateFestivalForm />);

    await fillValidForm(user);
    await user.click(screen.getByRole("button", { name: "Create" }));

    await waitFor(() => expect(createFestival).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createFestival).mock.calls[0][0]).toEqual({
      name: "Summer Fest",
      description: null,
      location: "Tallinn",
      startDate: "2027-06-30T21:00:00.000Z",
      endDate: "2027-07-03T20:59:59.000Z",
      timeZone: "Europe/Tallinn",
    });

    await waitFor(() => expect(screen.getByLabelText("Name")).toHaveValue(""));
  });

  test("shows the API error message when creation fails", async () => {
    const user = userEvent.setup();
    vi.mocked(createFestival).mockRejectedValue(new Error("Server exploded"));
    renderWithQueryClient(<CreateFestivalForm />);

    await fillValidForm(user);
    await user.click(screen.getByRole("button", { name: "Create" }));

    expect(await screen.findByText("Server exploded")).toBeInTheDocument();
    expect(screen.getByLabelText("Name")).toHaveValue("Summer Fest");
  });
});
