import { apiFetch } from "./apiClient";

export type PublicFestival = {
  id: string;
  name: string;
  description: string | null;
  location: string;
  startDate: string;
  endDate: string;
  timeZone: string;
};

export async function getPublicFestivals(): Promise<PublicFestival[]> {
  const res = await apiFetch("/festivals/public");

  if (!res.ok) throw new Error("Failed to load festivals");

  return await res.json();
}

export type PublicTicketType = {
  id: string;
  name: string;
  price: number;
  available: number;
};

export async function getPublicFestival(
  festivalId: string,
): Promise<PublicFestival> {
  const res = await apiFetch(`/festivals/public/${festivalId}`);

  if (!res.ok) throw new Error("Failed to load festival");

  return await res.json();
}

export async function getPublicTicketTypes(
  festivalId: string,
): Promise<PublicTicketType[]> {
  const res = await apiFetch(`/festivals/public/${festivalId}/ticket-types`);

  if (!res.ok) throw new Error("Failed to load ticket types");

  return await res.json();
}
