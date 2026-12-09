import { useCallback, useEffect, useState } from "react";
import { apiFetch, isAbortError, jsonRequest } from "../api";
import type {
  Calculation,
  CalculationSaveResult,
  MeterReading,
} from "../types";

type LoadState = { key: string; calculations: Calculation[] };

/** החישובים השמורים של שותף (חשמל ומים). */
export function useCalculations(partnerId: number) {
  const [version, setVersion] = useState(0);
  const [state, setState] = useState<LoadState | null>(null);

  const key = `${partnerId}:${version}`;

  useEffect(() => {
    const controller = new AbortController();

    apiFetch(
      `/Calculations?partnerId=${partnerId}`,
      "טעינת החישובים נכשלה",
      { signal: controller.signal }
    )
      .then((response) => response.json())
      .then((calculations: Calculation[]) => setState({ key, calculations }))
      .catch((err) => {
        if (isAbortError(err)) return;
        // כשל בטעינת החישובים לא חוסם את הצגת הקריאות
        setState({ key, calculations: [] });
      });

    return () => controller.abort();
  }, [partnerId, key]);

  const reload = useCallback(() => setVersion((v) => v + 1), []);

  const calculations = state?.key === key ? state.calculations : [];

  return { calculations, reload };
}

const day = (date: string) => date.slice(0, 10);

/** חישוב שמור שמתאים לקריאה: אותו מונה, אותן תקופה וקריאות. */
export function findCalculation(
  calculations: Calculation[],
  reading: MeterReading
): { calculation: Calculation; isCurrent: boolean } | null {
  const match = calculations.find(
    (c) =>
      c.meterType === reading.meterType &&
      day(c.previousReadingDate) === day(reading.previousReadingDate) &&
      day(c.currentReadingDate) === day(reading.currentReadingDate)
  );

  if (!match) return null;

  // אם הקריאות עודכנו אחרי החישוב - החישוב כבר לא מעודכן
  const isCurrent =
    match.previousReading === reading.previousReading &&
    match.currentReading === reading.currentReading;

  return { calculation: match, isCurrent };
}

export async function previewCalculation(readingId: number): Promise<Calculation> {
  const response = await apiFetch(
    "/Calculations/preview",
    "החישוב נכשל",
    jsonRequest("POST", { readingId })
  );
  return response.json();
}

export async function saveCalculation(
  readingId: number,
  sendEmail: boolean
): Promise<CalculationSaveResult> {
  const response = await apiFetch(
    "/Calculations",
    "שמירת החישוב נכשלה",
    jsonRequest("POST", { readingId, sendEmail })
  );
  return response.json();
}
