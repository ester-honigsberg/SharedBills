import { useCallback, useEffect, useState } from "react";
import { apiFetch, errorMessage, isAbortError, jsonRequest } from "../api";
import {
  METER_TYPE,
  type MeterReading,
  type MeterReadingRequest,
  type UtilityType,
} from "../types";

type LoadState = {
  key: string;
  readings: MeterReading[];
  error: string;
};

/** היסטוריית הקריאות של שותף לסוג מונה אחד. */
export function useMeterReadings(partnerId: number, utility: UtilityType) {
  const [version, setVersion] = useState(0);
  const [state, setState] = useState<LoadState | null>(null);

  const key = `${partnerId}:${utility}:${version}`;

  useEffect(() => {
    const controller = new AbortController();

    const params = new URLSearchParams({
      partnerId: String(partnerId),
      meterType: String(METER_TYPE[utility]),
    });

    apiFetch(
      `/PartnerMeterReadings?${params}`,
      "טעינת היסטוריית הקריאות נכשלה",
      { signal: controller.signal }
    )
      .then((response) => response.json())
      .then((readings: MeterReading[]) =>
        setState({ key, readings, error: "" })
      )
      .catch((err) => {
        if (isAbortError(err)) return;
        setState({
          key,
          readings: [],
          error: errorMessage(err, "אירעה שגיאה בטעינת הנתונים."),
        });
      });

    return () => controller.abort();
  }, [partnerId, utility, key]);

  const reload = useCallback(() => setVersion((v) => v + 1), []);

  // תוצאה שייכת לבקשה הנוכחית רק אם המפתח תואם; אחרת עדיין טוענים
  const current = state?.key === key ? state : null;

  return {
    readings: current?.readings ?? [],
    loadError: current?.error ?? "",
    loading: current === null,
    reload,
  };
}

/** יצירה (ללא id) או עדכון (עם id) של קריאה. זורקת Error כשנכשל. */
export async function saveReading(
  request: MeterReadingRequest,
  editingId?: number
): Promise<void> {
  const isEditing = editingId !== undefined;

  await apiFetch(
    isEditing ? `/PartnerMeterReadings/${editingId}` : "/PartnerMeterReadings",
    isEditing ? "עדכון הקריאה נכשל" : "שמירת הקריאה נכשלה",
    jsonRequest(isEditing ? "PUT" : "POST", request)
  );
}

export async function deleteReading(id: number): Promise<void> {
  await apiFetch(`/PartnerMeterReadings/${id}`, "מחיקת הקריאה נכשלה", {
    method: "DELETE",
  });
}
