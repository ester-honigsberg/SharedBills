import { useState, type FormEvent } from "react";
import { Save } from "lucide-react";
import { errorMessage } from "../../api";
import { changePassword } from "../../auth";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Field } from "../ui/Field";
import { Modal } from "../ui/Modal";

const MIN_LENGTH = 6;

export function ChangePasswordDialog({ onClose }: { onClose: () => void }) {
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [repeat, setRepeat] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [done, setDone] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();

    if (next !== repeat) {
      setError("הסיסמאות החדשות אינן זהות.");
      return;
    }

    setSaving(true);
    setError("");

    try {
      await changePassword(current, next);
      setDone(true);
    } catch (err) {
      setError(errorMessage(err, "החלפת הסיסמה נכשלה."));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal
      title="החלפת סיסמה"
      onClose={onClose}
      busy={saving}
      footer={
        done ? (
          <Button onClick={onClose}>סגירה</Button>
        ) : (
          <>
            <Button variant="primary" type="submit" form="password-form" disabled={saving} icon={<Save size={17} />}>
              {saving ? "שומר…" : "שמירת סיסמה"}
            </Button>
            <Button onClick={onClose} disabled={saving}>ביטול</Button>
          </>
        )
      }
    >
      {done ? (
        <Alert tone="success">הסיסמה הוחלפה.</Alert>
      ) : (
        <form id="password-form" className="form-grid" onSubmit={submit}>
          <Field label="סיסמה נוכחית">
            <input className="input" type="password" autoComplete="current-password" value={current}
              onChange={(e) => setCurrent(e.target.value)} required autoFocus />
          </Field>

          <Field label="סיסמה חדשה" hint={`לפחות ${MIN_LENGTH} תווים`}>
            <input className="input" type="password" autoComplete="new-password" value={next}
              onChange={(e) => setNext(e.target.value)} minLength={MIN_LENGTH} required />
          </Field>

          <Field label="הקלדה חוזרת של הסיסמה החדשה">
            <input className="input" type="password" autoComplete="new-password" value={repeat}
              onChange={(e) => setRepeat(e.target.value)} required />
          </Field>

          {error && <Alert tone="error">{error}</Alert>}
        </form>
      )}
    </Modal>
  );
}
