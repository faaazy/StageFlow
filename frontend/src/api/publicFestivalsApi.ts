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
