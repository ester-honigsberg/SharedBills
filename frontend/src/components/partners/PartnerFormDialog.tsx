import { useState, type FormEvent } from "react";
import { Save } from "lucide-react";
import type { Partner, PartnerInput } from "../../types";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Field } from "../ui/Field";
import { Modal } from "../ui/Modal";

type PartnerFormDialogProps = {
  // כשיש partner - עריכה, אחרת - הוספה
  partner?: Partner;
  saving: boolean;
  error: string;
  onSubmit: (values: Pick<PartnerInput, "name" | "email" | "isPrimary">) => Promise<boolean>;
  onClose: () => void;
};

export function PartnerFormDialog({
  partner,
  saving,
  error,
  onSubmit,
  onClose,
}: PartnerFormDialogProps) {
  const isEditing = partner !== undefined;

  const [name, setName] = useState(partner?.name ?? "");
  const [email, setEmail] = useState(partner?.email ?? "");
  const [isPrimary, setIsPrimary] = useState(false);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!name.trim()) return;

    const saved = await onSubmit({
      name: name.trim(),
      email: email.trim() || null,
      isPrimary,
    });

    if (saved) onClose();
  };

  return (
    <Modal
      title={isEditing ? "עריכת שותף" : "הוספת שותף"}
      onClose={onClose}
      busy={saving}
      footer={
        <>
          <Button variant="primary" type="submit" form="partner-form" disabled={saving} icon={<Save size={17} />}>
            {saving ? "שומר…" : isEditing ? "שמירת שינויים" : "שמירת שותף"}
          </Button>
          <Button onClick={onClose} disabled={saving}>
            ביטול
          </Button>
        </>
      }
    >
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

        <Field label="כתובת מייל" hint="לשם שליחת דוח הסיכום">
          <input
            className="input"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="name@example.com"
            dir="ltr"
          />
        </Field>

        {!isEditing && (
          <label className="checkbox">
            <input
              type="checkbox"
              checked={isPrimary}
              onChange={(e) => setIsPrimary(e.target.checked)}
            />
            שותף ראשי
          </label>
        )}

        {error && <Alert tone="error">{error}</Alert>}
      </form>
    </Modal>
  );
}
