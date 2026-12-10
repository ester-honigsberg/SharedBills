export function formatDate(date: string): string {
  const [year, month, day] = date.slice(0, 10).split("-");
  return `${day}/${month}/${year}`;
}

export function formatNumber(value: number, maxDecimals = 3): string {
  return value.toLocaleString("he-IL", { maximumFractionDigits: maxDecimals });
}

/** סכום בש״ח. ברירת מחדל 2 ספרות (סה״כ לתשלום); סכומי ביניים מוצגים ב-4. */
export function formatMoney(value: number, decimals = 2): string {
  return `${value.toLocaleString("he-IL", {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  })}\u00A0₪`;
}

/** מוסיף ימים לתאריך בפורמט yyyy-MM-dd. */
export function addDays(date: string, days: number): string {
  const result = new Date(`${date.slice(0, 10)}T00:00:00Z`);
  result.setUTCDate(result.getUTCDate() + days);
  return result.toISOString().slice(0, 10);
}

/** מספר הימים בטווח, כולל שני התאריכים. מחזיר null כשהטווח לא תקין. */
export function countDaysInclusive(from: string, to: string): number | null {
  if (!from || !to) return null;

  const start = Date.parse(`${from}T00:00:00Z`);
  const end = Date.parse(`${to}T00:00:00Z`);

  if (Number.isNaN(start) || Number.isNaN(end) || end < start) return null;

  return Math.round((end - start) / 86_400_000) + 1;
}

/** תאריך ושעה מקומיים בפורמט dd/MM/yyyy HH:mm (תואם לשאר התאריכים באתר). */
export function formatDateTime(isoUtc: string): string {
  // ערך בלי אזור זמן (בלי Z או +02:00) הוא UTC - מוסיפים Z כדי שיומר לשעון המקומי
  const hasZone = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(isoUtc);
  const date = new Date(hasZone ? isoUtc : `${isoUtc}Z`);
  const pad = (n: number) => String(n).padStart(2, "0");

  return (
    `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()} ` +
    `${pad(date.getHours())}:${pad(date.getMinutes())}`
  );
}
