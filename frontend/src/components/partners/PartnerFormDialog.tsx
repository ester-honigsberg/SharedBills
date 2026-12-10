import { useState, type FormEvent } from "react";
import { ArrowRight, Check, Save } from "lucide-react";
import type { Partner, PartnerInput } from "../../types";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Field } from "../ui/Field";
import { Modal } from "../ui/Modal";

type PartnerValues = Pick<PartnerInput, "name" | "email" | "isPrimary" | "bankDetails">;

type PartnerFormDialogProps = {
  // כשיש partner - עריכה, אחרת - הוספה
  partner?: Partner;
  // השותף הראשי הנוכחי (אם יש), מלבד השותף שנערך
  currentPrimary?: Partner;
  saving: boolean;
  error: string;
  onSubmit: (values: PartnerValues) => Promise<boolean>;
  onClose: () => void;
};

export function PartnerFormDialog({
  partner,
  currentPrimary,
  saving,
  error,
  onSubmit,
  onClose,
}: PartnerFormDialogProps) {
  const isEditing = partner !== undefined;

  const [name, setName] = useState(partner?.name ?? "");
  const [email, setEmail] = useState(partner?.email ?? "");
  const [isPrimary, setIsPrimary] = useState(partner?.isPrimary ?? false);
  const [bankDetails, setBankDetails] = useState(partner?.bankDetails ?? "");
  const [confirming, setConfirming] = useState(false);

  // סימון שותף כראשי כשכבר יש אחר: דורש אישור, כי התפקיד ופרטי הבנק עוברים
  const replacesPrimary = isPrimary && !partner?.isPrimary && currentPrimary !== undefined;

  const save = async () => {
    const saved = await onSubmit({
      name: name.trim(),
      email: email.trim() || null,
      isPrimary,
      bankDetails: isPrimary ? bankDetails.trim() || null : null,
    });

    if (saved) onClose();
    else setConfirming(false);
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!name.trim()) return;

    if (replacesPrimary && !confirming) {
      setConfirming(true);
      return;
    }

    await save();
  };

  return (
    <Modal
      title={isEditing ? "עריכת שותף" : "הוספת שותף"}
      onClose={onClose}
      busy={saving}
      footer={
        confirming ? (
          <>
            <Button variant="primary" onClick={save} disabled={saving} icon={<Check size={17} />}>
              {saving ? "שומר…" : "כן, להעביר את התפקיד"}
            </Button>
            <Button onClick={() => setConfirming(false)} disabled={saving} icon={<ArrowRight size={17} />}>
              חזרה לעריכה
            </Button>
          </>
        ) : (
          <>
            <Button variant="primary" type="submit" form="partner-form" disabled={saving} icon={<Save size={17} />}>
              {saving ? "שומר…" : isEditing ? "שמירת שינויים" : "שמירת שותף"}
            </Button>
            <Button onClick={onClose} disabled={saving}>
              ביטול
            </Button>
          </>
        )
      }
    >
      {confirming && currentPrimary ? (
        <Alert tone="info" title="כבר קיים שותף ראשי">
          {currentPrimary.name} מסומן כרגע כשותף הראשי. להעביר את התפקיד אל {name.trim()}?
          {currentPrimary.bankDetails
            ? ` פרטי הבנק של ${currentPrimary.name} יימחקו.`
            : ""}
        </Alert>
      ) : (
        <form id="partner-form" className="form-grid" onSubmit={handleSubmit}>
          <Field label="שם השותף">
            <input
              className="input"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="לדוגמה: ישראל ישראלי"
              required
              autoFocus
            />
          </Field>

          <Field label="כתובת דואר אלקטרוני" hint="לשם שליחת דוח הסיכום">
            <input
              className="input"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="name@example.com"
              dir="ltr"
            />
          </Field>

          <label className="checkbox checkbox--block">
            <input
              type="checkbox"
              checked={isPrimary}
              onChange={(e) => setIsPrimary(e.target.checked)}
            />
            <span>
              שותף ראשי
              <span className="field-hint">
                הדוחות נשלחים אליו וגם לשותף שחושב. ביטול הסימון משאיר את המערכת בלי שותף
                ראשי.
              </span>
            </span>
          </label>

          {isPrimary && (
            <Field
              label="פרטי בנק לתשלום (אופציונלי)"
              hint="יופיעו בדוח שנשלח לשותפים. הפרטים נמחקים אם התפקיד עובר לשותף אחר."
            >
              <textarea
                className="input input--area"
                value={bankDetails}
                onChange={(e) => setBankDetails(e.target.value)}
                placeholder={"בנק, סניף, מספר חשבון\nעל שם"}
                maxLength={500}
                rows={3}
                dir="auto"
              />
            </Field>
          )}

          {error && <Alert tone="error">{error}</Alert>}
        </form>
      )}
    </Modal>
  );
}
