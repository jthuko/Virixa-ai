const apiOrigin = (process.env.NEXT_PUBLIC_API_URL ?? "").replace(/\/$/, "");

export function apiRequest(path: string, options?: RequestInit) {
  return fetch(`${apiOrigin}${path}`, {
    ...options,
    cache: "no-store",
    credentials: "include",
  });
}

export function authRequest(action: string, options?: RequestInit) {
  return apiRequest(`/api/auth/${action}`, options);
}

export async function authenticatedMutation(path: string, body?: object, method = "POST", headers?: Record<string, string>) {
  const csrf = await authRequest("csrf");
  if (!csrf.ok) throw new Error("Account service is unavailable.");
  const { token } = await csrf.json();
  return apiRequest(path, {
    method,
    headers: { ...headers, "X-CSRF-Token": token, ...(body && { "Content-Type": "application/json" }) },
    body: body && JSON.stringify(body),
  });
}

export function changeSession(action: string, credentials?: { email: string; password: string }) {
  return authenticatedMutation(`/api/auth/${action}`, credentials);
}
