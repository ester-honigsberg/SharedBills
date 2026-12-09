import { useEffect, useState } from "react";
import { errorMessage } from "../../api";
import { fetchMessageHtml } from "../../hooks/useEmailOutbox";
import type { EmailMessage } from "../../types";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Loading } from "../ui/EmptyState";
import { Modal } from "../ui/Modal";

type EmailPreviewDialogProps = {
  message: EmailMessage;
  onClose: () => void;
};

type State =
  | { status: "loading" }
  | { status: "ready"; html: string }
  | { status: "error"; message: string };

export function EmailPreviewDialog({ message, onClose }: EmailPreviewDialogProps) {
  const [state, setState] = useState<State>({ status: "loading" });

  useEffect(() => {
    let cancelled = false;

    fetchMessageHtml(message.id)
      .then((html) => {
        if (!cancelled) setState({ status: "ready", html });
      })
      .catch((err) => {
        if (!cancelled)
          setState({ status: "error", message: errorMessage(err, "טעינת הדוח נכשלה.") });
      });

    return () => {
      cancelled = true;
    };
  }, [message.id]);

  return (
    <Modal
      title="תצוגת הדוח"
      subtitle={`נמען: ${message.toEmail}`}
      size="lg"
      onClose={onClose}
      footer={<Button onClick={onClose}>סגירה</Button>}
    >
      {state.status === "loading" && <Loading>טוען דוח…</Loading>}

      {state.status === "error" && <Alert tone="error">{state.message}</Alert>}

      {state.status === "ready" && (
        // sandbox ריק: התוכן מוצג כמסמך בלבד, בלי סקריפטים
        <iframe
          className="email-frame"
          title={message.subject}
          sandbox=""
          srcDoc={state.html}
        />
      )}
    </Modal>
  );
}
