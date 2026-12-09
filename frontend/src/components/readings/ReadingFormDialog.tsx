import { useState } from "react";
import { Save } from "lucide-react";
import { errorMessage } from "../../api";
import { saveReading } from "../../hooks/useMeterReadings";
import { countDaysInclusive } from "../../utils/format";
import {
  METER_TYPE,
  UTILITY_LABEL,
  type MeterReading,
  type UtilityType,
} from "../../types";
import {
  emptyReadingForm,
  validateReading,
  type ReadingFormValues,
} from "../../utils/readingValidation";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Field } from "../ui/Field";
import { Modal } from "../ui/Modal";

type ReadingFormDialogProps = {
  partnerId: number;
  partnerName: string;
  utility: UtilityType;
  // כשיש reading - עריכה, אחרת - הוספה
  reading?: MeterReading;
  // ערכי פתיחה מוצעים בהוספה: היום שאחרי סיום התקופה האחרונה והקריאה שבה הסתיימה
  suggestion?: { previousDate: string; previousReading: number };
  onSaved: (message: string) => void;
  onClose: () => void;
};

function initialValues(
  reading?: MeterReading,
  suggestion?: ReadingFormDialogProps["suggestion"]
): ReadingFormValues {
  if (!reading) {
    return {
      ...emptyReadingForm,
      previousDate: suggestion?.previousDate ?? "",
      previousReading: suggestion ? String(suggestion.previousReading) : "",
    };
  }

  return {
    previousDate: reading.previousReadingDate.slice(0, 10),
    currentDate: reading.currentReadingDate.slice(0, 10),
    previousReading: String(reading.previousReading),
    currentReading: String(reading.currentReading),
    isMeterReplacement: reading.isMeterReplacement,
  };
}

export function ReadingFormDialog({
  partnerId,
  partnerName,
  utility,
  reading,
  suggestion,
  onSaved,
  onClose,
}: ReadingFormDialogProps) {
  const isEditing = reading !== undefined;

  const [values, setValues] = useState(() => initialValues(reading, suggestion));
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const setField = <K extends keyof ReadingFormValues>(
    field: K,
    value: ReadingFormValues[K]
  ) =>
    setValues((prev) => ({ ...prev, [field]: value }));

  const days = countDaysInclusive(values.previousDate, values.currentDate);

  const handleSave = async () => {
    setError("");

    const validationError = validateReading(values);
    if (validationError) {
      setError(validationError);
      return;
    }

    setSaving(true);

    try {
      await saveReading(
        {
          partnerId,
          meterType: METER_TYPE[utility],
          previousReadingDate: values.previousDate,
          currentReadingDate: values.currentDate,
          previousReading: Number(values.previousReading),
          currentReading: Number(values.currentReading),
          isMeterReplacement: values.isMeterReplacement,
        },
        reading?.id
      );

      onSaved(isEditing ? "הקריאה עודכנה." : "הקריאה נשמרה.");
    } catch (err) {
      setError(
        errorMessage(err, "אירעה שגיאה בשמירת הקריאה.")
      );
      setSaving(false);
    }
  };

  return (
    <Modal
      title={isEditing ? "עריכת קריאה" : "הוספת קריאה"}
      subtitle={`מונה ${UTILITY_LABEL[utility]}, ${partnerName}`}
      onClose={onClose}
      busy={saving}
      footer={
        <>
          <Button variant="primary" onClick={handleSave} disabled={saving} icon={<Save size={17} />}>
            {saving ? "שומר…" : isEditing ? "שמירת שינויים" : "שמירת קריאה"}
          </Button>
          <Button onClick={onClose} disabled={saving}>
            ביטול
          </Button>
        </>
      }
    >
      <div className="form-grid form-grid--two">
        <Field label="מתאריך">
          <input
            className="input"
            type="date"
            value={values.previousDate}
            onChange={(e) => setField("previousDate", e.target.value)}
            autoFocus
          />
        </Field>

        <Field
          label="עד תאריך"
          hint={
            days
              ? `${days} ${days === 1 ? "יום" : "ימים"} בתקופה, כולל שני התאריכים`
              : "התאריך האחרון נכלל בתקופה"
          }
        >
          <input
            className="input"
            type="date"
            value={values.currentDate}
            min={values.previousDate || undefined}
            onChange={(e) => setField("currentDate", e.target.value)}
          />
        </Field>

        <Field label="קריאה קודמת">
          <input
            className="input"
            type="number"
            min="0"
            step="any"
            value={values.previousReading}
            onChange={(e) => setField("previousReading", e.target.value)}
          />
        </Field>

        <Field label="קריאה נוכחית">
          <input
            className="input"
            type="number"
            min="0"
            step="any"
            value={values.currentReading}
            onChange={(e) => setField("currentReading", e.target.value)}
          />
        </Field>
      </div>

      <label className="checkbox checkbox--block">
        <input
          type="checkbox"
          checked={values.isMeterReplacement}
          onChange={(e) => setField("isMeterReplacement", e.target.checked)}
        />
        <span>
          מונה חדש
          <span className="field-hint">
            המונה הוחלף בתחילת התקופה. בקריאה הקודמת יש להזין את הקריאה ההתחלתית של
            המונה החדש (בדרך כלל 0).
          </span>
        </span>
      </label>

      {error && (
        <Alert tone="error" title={isEditing ? "לא ניתן לעדכן את הקריאה" : "לא ניתן לשמור את הקריאה"}>
          {error}
        </Alert>
      )}
    </Modal>
  );
}
