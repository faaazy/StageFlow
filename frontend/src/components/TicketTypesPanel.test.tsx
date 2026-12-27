import { cleanup, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, test, vi } from "vitest";
import {
  createTicketType,
  getTicketTypes,
  type TicketType,
} from "../api/ticketTypesApi";
import { renderWithQueryClient } from "../test/test-utils";
import { TicketTypesPanel } from "./TicketTypesPanel";

vi.mock("../api/ticketTypesApi", () => ({
  getTicketTypes: vi.fn(),
  createTicketType: vi.fn(),
}));

const festivalId = "festival-1";

const vip: TicketType = {
  id: "t-1",
  festivalId,
  name: "VIP",
  price: 49.9,
  totalQuantity: 100,
};

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

async function fillForm(
  user: ReturnType<typeof userEvent.setup>,
  values: { name?: string; price?: string; quantity?: string },
) {
  if (values.name) await user.type(screen.getByLabelText("Name"), values.name);
  if (values.price) await user.type(screen.getByLabelText("Price"), values.price);
  if (values.quantity)
    await user.type(screen.getByLabelText("Total quantity"), values.quantity);
}

describe("TicketTypesPanel", () => {
  test("shows ticket types with the price formatted to two decimals", async () => {
    vi.mocked(getTicketTypes).mockResolvedValue([vip]);

    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);

    expect(await screen.findByText("VIP")).toBeInTheDocument();
    expect(screen.getByText("49.90")).toBeInTheDocument();
    expect(screen.getByText("100")).toBeInTheDocument();
    expect(screen.getByText("1 ticket type")).toBeInTheDocument();
  });

  test("shows the empty state when there are no ticket types", async () => {
    vi.mocked(getTicketTypes).mockResolvedValue([]);

    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);

    expect(await screen.findByText("No ticket types yet.")).toBeInTheDocument();
  });

  test("shows an error when ticket types fail to load", async () => {
    vi.mocked(getTicketTypes).mockRejectedValue(new Error("Failed to load ticket types"));

    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);

    expect(await screen.findByText("Failed to load ticket types")).toBeInTheDocument();
  });

  test("shows a validation error under every empty field and does not call the API", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([]);
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("No ticket types yet.");

    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(await screen.findByText("Ticket type name is required")).toBeInTheDocument();
    expect(screen.getByText("Price is required")).toBeInTheDocument();
    expect(screen.getByText("Total quantity is required")).toBeInTheDocument();
    expect(createTicketType).not.toHaveBeenCalled();
  });

  test("rejects a negative price", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([]);
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("No ticket types yet.");

    await fillForm(user, { name: "VIP", price: "-5", quantity: "10" });
    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(await screen.findByText("Price cannot be negative")).toBeInTheDocument();
    expect(createTicketType).not.toHaveBeenCalled();
  });

  test("rejects a quantity less than one", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([]);
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("No ticket types yet.");

    await fillForm(user, { name: "VIP", price: "10", quantity: "0" });
    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(
      await screen.findByText("Total quantity of tickets must be more than zero"),
    ).toBeInTheDocument();
    expect(createTicketType).not.toHaveBeenCalled();
  });

  test("rejects a fractional quantity with a clear message", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([]);
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("No ticket types yet.");

    await fillForm(user, { name: "VIP", price: "10", quantity: "2.5" });
    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(await screen.findByText(/whole number/i)).toBeInTheDocument();
    expect(createTicketType).not.toHaveBeenCalled();
  });

  test("submits numbers as numbers and clears the form afterwards", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([]);
    vi.mocked(createTicketType).mockResolvedValue(vip);
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("No ticket types yet.");

    await fillForm(user, { name: "  VIP  ", price: "49.90", quantity: "100" });
    await user.click(screen.getByRole("button", { name: "Add" }));

    await waitFor(() => expect(createTicketType).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createTicketType).mock.calls[0]).toEqual([
      festivalId,
      { name: "VIP", price: 49.9, totalQuantity: 100 },
    ]);
    await waitFor(() => expect(screen.getByLabelText("Name")).toHaveValue(""));
    expect(screen.getByLabelText("Price")).toHaveValue(null);
    expect(screen.getByLabelText("Total quantity")).toHaveValue(null);
  });

  test("shows the server message when the name is already taken", async () => {
    const user = userEvent.setup();
    vi.mocked(getTicketTypes).mockResolvedValue([vip]);
    vi.mocked(createTicketType).mockRejectedValue(
      new Error("Ticket type with this name already exists"),
    );
    renderWithQueryClient(<TicketTypesPanel festivalId={festivalId} />);
    await screen.findByText("VIP");

    await fillForm(user, { name: "VIP", price: "10", quantity: "5" });
    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(
      await screen.findByText("Ticket type with this name already exists"),
    ).toBeInTheDocument();
  });
});
