// כתובת בסיס ל-API. ניתן לשנות דרך VITE_API_URL (ראו .env.example)
export const API_BASE: string =
  import.meta.env.VITE_API_URL ?? "http://localhost:5143/api";

import { getToken, setToken } from "./authToken";

const OFFLINE_MESSAGE = "לא ניתן להתחבר לשרת. בדוק שהשרת פועל.";

// הופך תשובת שגיאה של השרת להודעה קריאה
async function getErrorMessage(
  response: Response,
  fallback: string
): Promise<string> {
  const text = await response.text();

  if (!text) {
    return `${fallback} (קוד ${response.status}).`;
  }

  let message = text;

  try {
    const data = JSON.parse(text);

    if (typeof data === "string") {
      message = data;
    } else if (data.detail) {
      message = data.detail;
    } else if (data.title) {
      message = data.title;
    } else if (data.message) {
      message = data.message;
    } else if (data.errors) {
      message = Object.values(data.errors as Record<string, string[]>)
        .flat()
        .join(" ");
    }
  } catch {
    // התשובה אינה JSON - נשתמש בטקסט כמו שהוא
  }

  return message || `${fallback} (קוד ${response.status}).`;
}

export function isAbortError(error: unknown): boolean {
  return error instanceof DOMException && error.name === "AbortError";
}

export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

/** קריאה ל-API. זורקת Error עם הודעה בעברית כשהקריאה נכשלת. */
export async function apiFetch(
  path: string,
  failureMessage: string,
  init?: RequestInit
): Promise<Response> {
  let response: Response;

  const token = getToken();
  const headers = new Headers(init?.headers);
  if (token) headers.set("Authorization", `Bearer ${token}`);

  try {
    response = await fetch(`${API_BASE}${path}`, { ...init, headers });
  } catch (error) {
    if (isAbortError(error)) throw error;
    throw new Error(OFFLINE_MESSAGE, { cause: error });
  }

  // כניסה שפג תוקפה: מנקים את האסימון והמערכת מציגה את מסך הכניסה.
  // מסלולי /auth מטפלים בשגיאות שלהם בעצמם (למשל סיסמה שגויה).
  if (response.status === 401 && !path.startsWith("/auth/")) {
    setToken(null);
  }

  if (!response.ok) {
    throw new Error(await getErrorMessage(response, failureMessage));
  }

  return response;
}

export function jsonRequest(method: string, body: unknown): RequestInit {
  return {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  };
}
