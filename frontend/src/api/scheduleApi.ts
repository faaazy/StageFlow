import { apiFetch } from "./apiClient";

// GET type
export type SchedulePerformance = {
  id: string;
  stageId: string;
  stageName: string;
  artistId: string;
  artistName: string;
  startTime: string;
  endTime: string;
};

// GET request
export async function getPerformances(): Promise<SchedulePerformance[]> {
  const res = await apiFetch("/schedule/performances");

  if (!res.ok) {
    throw new Error("we couldnt get all the performances for you(");
  }

  const data = await res.json();

  return data;
}

// POST type
export type CreatePerformanceRequest = {
  stageId: string;
  artistId: string;
  startTime: string;
  endTime: string;
};

export type PerformanceResponse = {
  id: string;
  stageId: string;
  artistId: string;
  startTime: string;
  endTime: string;
};

export async function createPerformance(
  request: CreatePerformanceRequest,
): Promise<PerformanceResponse> {
  const res = await apiFetch("/schedule/performances", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });

  if (res.status === 409) {
    throw new Error("This performance conflicts with another performance.");
  }

  if (res.status === 400) {
    const message: string = await res.json();
    throw new Error(message);
  }

  if (res.status === 403)
    throw new Error("You can only schedule performances in your own festivals");

  if (res.status === 404) throw new Error("Stage or artist not found");

  if (!res.ok) {
    throw new Error("Could not create performance.");
  }

  return await res.json();
}

// GET festival performances req
export async function getFestivalPerformances(
  festivalId: string,
): Promise<SchedulePerformance[]> {
  const res = await apiFetch(`/festivals/${festivalId}/performances`);

  if (res.status === 404) throw new Error("Festival not found");

  if (!res.ok) throw new Error("Failed to load schedule");

  return await res.json();
}
