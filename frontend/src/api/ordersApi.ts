import { apiFetch } from "./apiClient";

export type OrderItem = {
  id: string;
  ticketTypeId: string;
  quantity: number;
  unitPrice: number;
};

type OrderStatus = "Reserved" | "Confirmed" | "Cancelled";

export type Order = {
  id: string;
  festivalId: string;
  status: OrderStatus;
  createdAt: string;
  expiresAt: string;
  totalPrice: number;
  items: OrderItem[];
};

export type CreateOrderItem = {
  ticketTypeId: string;
  quantity: number;
};

export async function createOrder(
  festivalId: string,
  items: CreateOrderItem[],
): Promise<Order> {
  const res = await apiFetch(`/festivals/${festivalId}/orders`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ items }),
  });

  if (res.status === 401) throw new Error("Log in to buy tickets");

  if (res.status === 400 || res.status === 409) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (!res.ok) throw new Error("Failed to create order");

  return res.json();
}
