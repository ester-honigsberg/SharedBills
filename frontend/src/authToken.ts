// אסימון הכניסה. נשמר בדפדפן כדי שלא יידרשו להיכנס בכל רענון.
// האחסון עלול להיכשל (חלון פרטי, חסימה), ולכן הוא עטוף ב-try, ותמיד יש עותק בזיכרון.
const KEY = "sharedbills.token";

let memoryToken: string | null = null;
const listeners = new Set<() => void>();

function readStored(): string | null {
  try {
    return localStorage.getItem(KEY);
  } catch {
    return null;
  }
}

memoryToken = readStored();

export function getToken(): string | null {
  return memoryToken;
}

export function setToken(token: string | null): void {
  memoryToken = token;

  try {
    if (token) localStorage.setItem(KEY, token);
    else localStorage.removeItem(KEY);
  } catch {
    // ממשיכים עם העותק שבזיכרון
  }

  listeners.forEach((listener) => listener());
}

export function subscribeToken(listener: () => void): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}
