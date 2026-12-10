import { apiFetch, jsonRequest } from "./api";
import { setToken } from "./authToken";

export type AuthStatus = { passwordSet: boolean; authenticated: boolean };
export type ResetOptions = {
  emailAvailable: boolean;
  maskedEmail: string | null;
  reason: string;
};

async function tokenFrom(response: Response): Promise<void> {
  const data: { token: string } = await response.json();
  setToken(data.token);
}

export async function fetchAuthStatus(signal?: AbortSignal): Promise<AuthStatus> {
  const response = await apiFetch("/auth/status", "בדיקת מצב הכניסה נכשלה", { signal });
  return response.json();
}

export async function setupPassword(password: string): Promise<void> {
  await tokenFrom(
    await apiFetch("/auth/setup", "הגדרת הסיסמה נכשלה", jsonRequest("POST", { password }))
  );
}

export async function login(password: string): Promise<void> {
  await tokenFrom(
    await apiFetch("/auth/login", "הכניסה נכשלה", jsonRequest("POST", { password }))
  );
}

export async function logout(): Promise<void> {
  try {
    await apiFetch("/auth/logout", "", { method: "POST" });
  } catch {
    // גם אם השרת לא זמין, מנתקים את הדפדפן
  }
  setToken(null);
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  await tokenFrom(
    await apiFetch(
      "/auth/change-password",
      "החלפת הסיסמה נכשלה",
      jsonRequest("POST", { currentPassword, newPassword })
    )
  );
}

export async function fetchResetOptions(): Promise<ResetOptions> {
  const response = await apiFetch("/auth/reset-options", "בדיקת אפשרויות האיפוס נכשלה");
  return response.json();
}

export async function requestReset(): Promise<void> {
  await apiFetch("/auth/reset-request", "שליחת הקוד נכשלה", { method: "POST" });
}

export async function confirmReset(code: string, newPassword: string): Promise<void> {
  await tokenFrom(
    await apiFetch(
      "/auth/reset-confirm",
      "איפוס הסיסמה נכשל",
      jsonRequest("POST", { code, newPassword })
    )
  );
}
