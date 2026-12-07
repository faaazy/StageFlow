import { apiFetch } from "./apiClient";

// ARTIST type
export type Artist = {
  id: string;
  organizerId: string;
  name: string;
};

// GET request
export async function getMyArtists(): Promise<Artist[]> {
  const res = await apiFetch("/artists/mine");

  if (!res.ok) throw new Error("Failed to load artists");

  return await res.json();
}

// CREATE type request
export type CreateArtistRequest = {
  name: string;
};

// POST request
export async function createArtist(
  request: CreateArtistRequest,
): Promise<Artist> {
  const res = await apiFetch("/artists", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });

  if (res.status === 400) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (!res.ok) throw new Error("Failed to create artist");

  return await res.json();
}
