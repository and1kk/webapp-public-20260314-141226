const API_BASE = import.meta.env.VITE_API_URL ?? "";

export async function apiRequest<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...init?.headers,
    },
    ...init,
  });

  if (!response.ok) {
    const fallback = `Request failed: ${response.status}`;
    let message = fallback;

    try {
      const errorBody = (await response.json()) as {
        message?: string;
        detail?: string;
        title?: string;
        errors?: Record<string, string[]>;
      };

      if (errorBody.errors) {
        const validationMessage = Object.values(errorBody.errors)
          .flat()
          .filter(Boolean)
          .join(" ");

        message = validationMessage || errorBody.title || fallback;
      } else {
        message = errorBody.message ?? errorBody.detail ?? errorBody.title ?? fallback;
      }
    } catch {
      // ignore invalid json body
    }

    throw new Error(message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}
