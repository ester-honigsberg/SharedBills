import { useEffect, useRef, useState } from "react";
import { Printer } from "lucide-react";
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
  const frameRef = useRef<HTMLIFrameElement>(null);

  const print = () => {
    const frame = frameRef.current?.contentWindow;
    frame?.focus();
    frame?.print();
  };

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
      footer={
        <>
          <Button
            variant="primary"
            icon={<Printer size={17} />}
            onClick={print}
            disabled={state.status !== "ready"}
          >
            הדפסה
          </Button>
          <Button onClick={onClose}>סגירה</Button>
        </>
      }
    >
      {state.status === "loading" && <Loading>טוען דוח…</Loading>}

      {state.status === "error" && <Alert tone="error">{state.message}</Alert>}

      {state.status === "ready" && (
        // בלי allow-scripts: התוכן מוצג כמסמך בלבד ולא מריץ סקריפטים.
        // allow-same-origin ו-allow-modals נדרשים רק כדי שהכפתור "הדפסה" יוכל להדפיס אותו.
        <iframe
          ref={frameRef}
          className="email-frame"
          title={message.subject}
          sandbox="allow-same-origin allow-modals"
          srcDoc={state.html}
        />
      )}
    </Modal>
  );
}
