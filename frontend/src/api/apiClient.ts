import { getToken } from "../auth/tokenStorage";

let onUnauthorized: (() => void) | null = null;

export function setUnauthorizedHandler(handler: (() => void) | null) {
  onUnauthorized = handler;
}

export async function apiFetch(
  path: string,
  options: RequestInit = {},
): Promise<Response> {
  const finalPath = `http://localhost:5178${path}`;

  const token = getToken();
  const headers = new Headers(options.headers);

  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const res = await fetch(finalPath, { ...options, headers });

  if (res.status === 401 && token) {
    onUnauthorized?.();
  }

  return res;
}
