import { useCallback, useEffect, useState } from "react";
import { apiFetch, errorMessage, jsonRequest } from "../api";
import type { Partner, PartnerInput } from "../types";

const LOAD_FAILED = "לא ניתן לטעון את רשימת השותפים";

async function fetchPartners(): Promise<Partner[]> {
  const response = await apiFetch("/Partners", LOAD_FAILED);
  return response.json();
}

export function usePartners() {
  const [partners, setPartners] = useState<Partner[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  // טעינה ראשונית
  useEffect(() => {
    fetchPartners()
      .then(setPartners)
      .catch((err) => setError(errorMessage(err, LOAD_FAILED)))
      .finally(() => setLoading(false));
  }, []);

  // טעינה מחדש אחרי שינוי
  const reload = useCallback(async () => {
    try {
      setPartners(await fetchPartners());
      setError("");
    } catch (err) {
      setError(errorMessage(err, LOAD_FAILED));
    }
  }, []);

  // מריץ פעולת כתיבה, ואם הצליחה - טוען מחדש את הרשימה
  const mutate = async (
    action: () => Promise<unknown>,
    failureMessage: string
  ): Promise<boolean> => {
    setSaving(true);
    setError("");

    try {
      await action();
      await reload();
      return true;
    } catch (err) {
      setError(errorMessage(err, failureMessage));
      return false;
    } finally {
      setSaving(false);
    }
  };

  const addPartner = (input: PartnerInput) =>
    mutate(
      () => apiFetch("/Partners", "שמירת השותף נכשלה", jsonRequest("POST", input)),
      "שמירת השותף נכשלה"
    );

  const updatePartner = (partner: Partner, changes: Partial<PartnerInput>) => {
    const { id, ...current } = partner;
    return mutate(
      () =>
        apiFetch(
          `/Partners/${id}`,
          "עדכון השותף נכשל",
          jsonRequest("PUT", { ...current, ...changes })
        ),
      "עדכון השותף נכשל"
    );
  };

  const toggleActive = (partner: Partner) =>
    updatePartner(partner, { isActive: !partner.isActive });

  const clearError = () => setError("");

  return {
    partners,
    loading,
    saving,
    error,
    clearError,
    addPartner,
    updatePartner,
    toggleActive,
  };
}
