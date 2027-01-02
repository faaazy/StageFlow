import { cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, test, vi } from "vitest";
import { createOrder } from "../api/ordersApi";
import { renderWithQueryClient } from "../test/test-utils";
import { TicketPurchase } from "./TicketPurchase";

vi.mock("../api/ordersApi", () => ({
  createOrder: vi.fn(),
}));

const ticketTypes = [
  { id: "type-1", name: "VIP", price: 120, available: 7 },
  { id: "type-2", name: "Standard", price: 25.5, available: 0 },
];

function renderPurchase() {
  renderWithQueryClient(
    <TicketPurchase festivalId="festival-1" ticketTypes={ticketTypes} />,
  );
}

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("TicketPurchase", () => {
  test("blocks reserving until a quantity is chosen", () => {
    renderPurchase();

    expect(
      screen.getByRole("button", { name: "Reserve tickets" }),
    ).toBeDisabled();
    expect(screen.getByLabelText("Quantity for Standard")).toBeDisabled();
  });

  test("sends only chosen tickets and shows the total", async () => {
    const user = userEvent.setup();
    vi.mocked(createOrder).mockResolvedValue({
      id: "order-1",
      festivalId: "festival-1",
      status: "Reserved",
      createdAt: "2027-01-01T10:00:00Z",
      expiresAt: "2027-01-01T10:10:00Z",
      totalPrice: 240,
      items: [],
    });
    renderPurchase();

    await user.type(screen.getByLabelText("Quantity for VIP"), "2");
    await user.click(screen.getByRole("button", { name: "Reserve tickets" }));

    expect(await screen.findByText(/Total: 240\.00/)).toBeInTheDocument();
    expect(createOrder).toHaveBeenCalledWith("festival-1", [
      { ticketTypeId: "type-1", quantity: 2 },
    ]);
    expect(screen.getByLabelText("Quantity for VIP")).toHaveValue(0);
  });

  test("shows the server error", async () => {
    const user = userEvent.setup();
    vi.mocked(createOrder).mockRejectedValue(new Error("Not enough tickets"));
    renderPurchase();

    await user.type(screen.getByLabelText("Quantity for VIP"), "2");
    await user.click(screen.getByRole("button", { name: "Reserve tickets" }));

    expect(await screen.findByText("Not enough tickets")).toBeInTheDocument();
  });
});
