import { apiFetch } from "./apiClient";

export type TicketType = {
  id: string;
  festivalId: string;
  name: string;
  price: number;
  totalQuantity: number;
};

export async function getTicketTypes(
  festivalId: string,
): Promise<TicketType[]> {
  const res = await apiFetch(`/festivals/${festivalId}/ticket-types`);

  if (res.status === 404) throw new Error("Festival not found");

  if (!res.ok) throw new Error("Failed to load ticket types");

  return await res.json();
}

export type CreateTicketTypeRequest = {
  name: string;
  price: number;
  totalQuantity: number;
};

export async function createTicketType(
  festivalId: string,
  request: CreateTicketTypeRequest,
): Promise<TicketType> {
  const res = await apiFetch(`/festivals/${festivalId}/ticket-types`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });

  if (res.status === 400) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (res.status === 403)
    throw new Error("You can only add ticket types to your own festivals");

  if (res.status === 404) throw new Error("Festival not found");

  if (res.status === 409) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (!res.ok) throw new Error("Failed to create ticket type");

  return await res.json();
}
