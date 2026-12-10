/**
 * פענוח תאריך שהמשתמש הקליד. מחזיר yyyy-MM-dd, או null כשהטקסט לא תקין.
 *
 * צורות נתמכות:
 *   -0          היום
 *   -3          לפני 3 ימים   (+2 = בעוד יומיים)
 *   10/12/2026  וגם 10.12.2026, 10-12-2026, 10/12/26
 *   10/12       השנה הנוכחית
 *   10122026    או 101226
 *   2026-12-10  (פורמט ISO)
 */
export function parseDateText(text: string, today: Date = new Date()): string | null {
  const value = text.trim();
  if (!value) return null;

  const relative = /^([-+])\s*(\d{1,4})$/.exec(value);
  if (relative) {
    const days = Number(relative[2]) * (relative[1] === "-" ? -1 : 1);
    const d = new Date(today.getFullYear(), today.getMonth(), today.getDate() + days);
    return toIso(d.getFullYear(), d.getMonth() + 1, d.getDate());
  }

  const iso = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(value);
  if (iso) return build(Number(iso[1]), Number(iso[2]), Number(iso[3]));

  const parts = /^(\d{1,2})[./-](\d{1,2})(?:[./-](\d{2}|\d{4}))?$/.exec(value);
  if (parts) {
    const year = parts[3] ? expandYear(parts[3]) : today.getFullYear();
    return build(year, Number(parts[2]), Number(parts[1]));
  }

  const digits = /^(\d{2})(\d{2})(\d{2}|\d{4})$/.exec(value);
  if (digits) return build(expandYear(digits[3]), Number(digits[2]), Number(digits[1]));

  return null;
}

/** yyyy-MM-dd → dd/MM/yyyy להצגה בשדה. */
export function isoToDisplay(iso: string): string {
  if (!iso) return "";
  const [y, m, d] = iso.slice(0, 10).split("-");
  return `${d}/${m}/${y}`;
}

function expandYear(text: string): number {
  return text.length === 2 ? 2000 + Number(text) : Number(text);
}

function build(year: number, month: number, day: number): string | null {
  if (month < 1 || month > 12 || day < 1 || year < 1900 || year > 2999) return null;

  const d = new Date(year, month - 1, day);
  if (d.getMonth() !== month - 1 || d.getDate() !== day) return null; // למשל 31/02

  return toIso(year, month, day);
}

function toIso(year: number, month: number, day: number): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${year}-${pad(month)}-${pad(day)}`;
}
