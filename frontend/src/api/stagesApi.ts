import { apiFetch } from "./apiClient";

// STAGE type
export type Stage = {
  id: string;
  festivalId: string;
  name: string;
};

// GET request
export async function getStages(festivalId: string): Promise<Stage[]> {
  const res = await apiFetch(`/festivals/${festivalId}/stages`);

  if (res.status === 404) throw new Error("Festival not found");

  if (!res.ok) throw new Error("Failed to load stages");

  return await res.json();
}

// CREATE type request
export type CreateStageRequest = {
  name: string;
};

// POST request
export async function createStage(
  festivalId: string,
  request: CreateStageRequest,
): Promise<Stage> {
  const res = await apiFetch(`/festivals/${festivalId}/stages`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });

  if (res.status === 400) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (res.status === 403)
    throw new Error("You can only add stages to your own festivals");

  if (res.status === 404) throw new Error("Festival not found");

  if (!res.ok) throw new Error("Failed to create stage");

  return await res.json();
}
