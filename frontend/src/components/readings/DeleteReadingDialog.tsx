import type { MeterReading } from "../../types";
import { formatDate } from "../../utils/format";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Modal } from "../ui/Modal";

type DeleteReadingDialogProps = {
  reading: MeterReading;
  deleting: boolean;
  error: string;
  onConfirm: () => void;
  onClose: () => void;
};

export function DeleteReadingDialog({
  reading,
  deleting,
  error,
  onConfirm,
  onClose,
}: DeleteReadingDialogProps) {
  return (
    <Modal
      title="מחיקת קריאה"
      size="sm"
      onClose={onClose}
      busy={deleting}
      footer={
        <>
          <Button variant="danger" onClick={onConfirm} disabled={deleting}>
            {deleting ? "מוחק…" : "מחיקת הקריאה"}
          </Button>
          <Button onClick={onClose} disabled={deleting}>
            ביטול
          </Button>
        </>
      }
    >
      <p>
        הקריאה לתקופה{" "}
        <strong>
          {formatDate(reading.previousReadingDate)} עד {formatDate(reading.currentReadingDate)}
        </strong>{" "}
        תימחק ולא ניתן יהיה לשחזר אותה.
      </p>

      {error && <Alert tone="error">{error}</Alert>}
    </Modal>
  );
}
