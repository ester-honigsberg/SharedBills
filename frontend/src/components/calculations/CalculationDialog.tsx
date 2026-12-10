import { useEffect, useState } from "react";
import { Calculator } from "lucide-react";
import { errorMessage, isAbortError } from "../../api";
import { previewCalculation, saveCalculation } from "../../hooks/useCalculations";
import {
  UTILITY_LABEL,
  type Calculation,
  type CalculationSaveResult,
  type MeterReading,
  type Partner,
  type UtilityType,
} from "../../types";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Loading } from "../ui/EmptyState";
import { Modal } from "../ui/Modal";
import { CalculationBreakdown } from "./CalculationBreakdown";

type CalculationDialogProps = {
  partner: Partner;
  utility: UtilityType;
  reading: MeterReading;
  // נקרא אחרי שמירה, כדי לרענן את הטבלה שמאחורי החלונית
  onSaved: () => void;
  onClose: () => void;
};

type PreviewState =
  | { status: "loading" }
  | { status: "ready"; calculation: Calculation }
  | { status: "error"; message: string };

function emailMessages(result: CalculationSaveResult) {
  const { emails } = result;
  if (!emails) return { success: "החישוב נשמר.", skipped: "" };

  const success =
    emails.queued === 0
      ? "החישוב נשמר, אבל לא נוספו דוחות לתור השליחה."
      : emails.queued === 1
        ? "החישוב נשמר. דוח אחד נוסף לתור השליחה, והוא יישלח כשיש חיבור לאינטרנט."
        : `החישוב נשמר. ${emails.queued} דוחות נוספו לתור השליחה, והם יישלחו כשיש חיבור לאינטרנט.`;

  const skipped = emails.skippedNoEmail.length
    ? `לא נוצר דוח עבור ${emails.skippedNoEmail.join(", ")}: לא הוגדרה כתובת דואר אלקטרוני.`
    : "";

  return { success, skipped };
}

export function CalculationDialog({
  partner,
  utility,
  reading,
  onSaved,
  onClose,
}: CalculationDialogProps) {
  const [preview, setPreview] = useState<PreviewState>({ status: "loading" });
  const [sendEmail, setSendEmail] = useState(true);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState("");
  const [saved, setSaved] = useState<CalculationSaveResult | null>(null);

  useEffect(() => {
    let cancelled = false;

    previewCalculation(reading.id)
      .then((calculation) => {
        if (!cancelled) setPreview({ status: "ready", calculation });
      })
      .catch((err) => {
        if (cancelled || isAbortError(err)) return;
        setPreview({ status: "error", message: errorMessage(err, "החישוב נכשל.") });
      });

    return () => {
      cancelled = true;
    };
  }, [reading.id]);

  const handleSave = async () => {
    setSaving(true);
    setSaveError("");

    try {
      const result = await saveCalculation(reading.id, sendEmail);
      setSaved(result);
      onSaved();
    } catch (err) {
      setSaveError(errorMessage(err, "שמירת החישוב נכשלה."));
    } finally {
      setSaving(false);
    }
  };

  const calculation =
    saved?.calculation ?? (preview.status === "ready" ? preview.calculation : null);

  const messages = saved ? emailMessages(saved) : null;

  return (
    <Modal
      title={`חישוב חשבון ${UTILITY_LABEL[utility]}`}
      subtitle={`משפחת ${partner.name}`}
      size="lg"
      onClose={onClose}
      busy={saving}
      footer={
        saved ? (
          <Button variant="primary" onClick={onClose}>
            סיום
          </Button>
        ) : (
          <>
            <Button
              variant="primary"
              icon={<Calculator size={17} />}
              onClick={handleSave}
              disabled={saving || preview.status !== "ready"}
            >
              {saving ? "שומר…" : "שמירת החישוב"}
            </Button>
            <Button onClick={onClose} disabled={saving}>
              ביטול
            </Button>
          </>
        )
      }
    >
      {preview.status === "loading" && <Loading>מחשב…</Loading>}

      {preview.status === "error" && (
        <Alert tone="error" title="לא ניתן לחשב">
          {preview.message}
        </Alert>
      )}

      {messages && (
        <>
          <Alert tone="success">{messages.success}</Alert>
          {messages.skipped && <Alert tone="info">{messages.skipped}</Alert>}
        </>
      )}

      {calculation && <CalculationBreakdown calculation={calculation} />}

      {preview.status === "ready" && !saved && (
        <label className="checkbox checkbox--block">
          <input
            type="checkbox"
            checked={sendEmail}
            onChange={(e) => setSendEmail(e.target.checked)}
          />
          <span>
            הכנת דוח בדואר אלקטרוני לשותף הראשי ולשותף שחושב
            <span className="field-hint">הדוח יישלח אוטומטית כשיש חיבור לאינטרנט.</span>
          </span>
        </label>
      )}

      {saveError && (
        <Alert tone="error" title="לא ניתן לשמור את החישוב">
          {saveError}
        </Alert>
      )}
    </Modal>
  );
}
