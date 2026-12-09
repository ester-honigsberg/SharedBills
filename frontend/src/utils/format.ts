export function formatDate(date: string): string {
  const [year, month, day] = date.slice(0, 10).split("-");
  return `${day}/${month}/${year}`;
}

export function formatNumber(value: number, maxDecimals = 3): string {
  return value.toLocaleString("he-IL", { maximumFractionDigits: maxDecimals });
}

export function formatMoney(value: number): string {
  return `${value.toLocaleString("he-IL", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })} ₪`;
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
  const date = new Date(isoUtc);
  const pad = (n: number) => String(n).padStart(2, "0");

  return (
    `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()} ` +
    `${pad(date.getHours())}:${pad(date.getMinutes())}`
  );
}
