import { useState } from "react";
import { RefreshCw, Send } from "lucide-react";
import { errorMessage } from "../../api";
import { retryMessage, sendPendingNow, useEmailOutbox } from "../../hooks/useEmailOutbox";
import { EMAIL_STATUS, type EmailMessage, type SendNowResult } from "../../types";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { EmptyState, Loading } from "../ui/EmptyState";
import { PageHeader } from "../ui/PageHeader";
import { EmailPreviewDialog } from "./EmailPreviewDialog";
import { EmailsTable } from "./EmailsTable";

type Filter = "all" | "pending" | "sent" | "failed";

const filterLabels: { filter: Filter; label: string }[] = [
  { filter: "all", label: "הכול" },
  { filter: "pending", label: "ממתינות" },
  { filter: "sent", label: "נשלחו" },
  { filter: "failed", label: "נכשלו" },
];

const statusOf: Record<Exclude<Filter, "all">, number> = {
  pending: EMAIL_STATUS.pending,
  sent: EMAIL_STATUS.sent,
  failed: EMAIL_STATUS.failed,
};

type Notice = { tone: "success" | "info" | "error"; text: string };

function describeSendResult(result: SendNowResult): Notice {
  if (result.sent > 0) {
    const sent = result.sent === 1 ? "הודעה אחת נשלחה" : `${result.sent} הודעות נשלחו`;
    return {
      tone: "success",
      text:
        result.stillPending > 0
          ? `${sent}. ${result.stillPending} עדיין ממתינות.`
          : `${sent}.`,
    };
  }

  if (result.info) return { tone: "info", text: result.info };

  if (result.stillPending > 0) {
    return {
      tone: "error",
      text: "לא ניתן היה לשלוח את ההודעות. פרטי השגיאה מופיעים בטבלה.",
    };
  }

  return { tone: "info", text: "אין הודעות ממתינות לשליחה." };
}

export function EmailsPage() {
  const { messages, error, loading, reload } = useEmailOutbox();

  const [filter, setFilter] = useState<Filter>("all");
  const [sending, setSending] = useState(false);
  const [retrying, setRetrying] = useState(false);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [previewing, setPreviewing] = useState<EmailMessage | null>(null);

  const count = (f: Filter) =>
    f === "all" ? messages.length : messages.filter((m) => m.status === statusOf[f]).length;

  const visible =
    filter === "all" ? messages : messages.filter((m) => m.status === statusOf[filter]);

  const handleSendNow = async () => {
    setSending(true);
    setNotice(null);

    try {
      setNotice(describeSendResult(await sendPendingNow()));
      reload();
    } catch (err) {
      setNotice({ tone: "error", text: errorMessage(err, "השליחה נכשלה.") });
    } finally {
      setSending(false);
    }
  };

  const handleRetry = async (message: EmailMessage) => {
    setRetrying(true);
    setNotice(null);

    try {
      await retryMessage(message.id);
      setNotice({ tone: "info", text: "ההודעה הוחזרה לתור ותישלח בקרוב." });
      reload();
    } catch (err) {
      setNotice({ tone: "error", text: errorMessage(err, "החזרת ההודעה לתור נכשלה.") });
    } finally {
      setRetrying(false);
    }
  };

  return (
    <>
      <PageHeader
        title="דואר אלקטרוני"
        description="דוחות החישוב שממתינים לשליחה ואלה שכבר נשלחו. ההודעות נשלחות אוטומטית כשיש חיבור לאינטרנט."
        actions={
          <>
            <Button icon={<RefreshCw size={16} />} onClick={reload}>
              רענון
            </Button>
            <Button
              variant="primary"
              icon={<Send size={16} />}
              onClick={handleSendNow}
              disabled={sending || count("pending") === 0}
            >
              {sending ? "שולח…" : "שליחה עכשיו"}
            </Button>
          </>
        }
      />

      {notice && <Alert tone={notice.tone}>{notice.text}</Alert>}
      {error && <Alert tone="error">{error}</Alert>}

      <div className="segmented" role="tablist" aria-label="סינון לפי סטטוס">
        {filterLabels.map(({ filter: f, label }) => (
          <button
            key={f}
            type="button"
            role="tab"
            aria-selected={filter === f}
            className="segmented-tab"
            onClick={() => setFilter(f)}
          >
            {label} ({count(f)})
          </button>
        ))}
      </div>

      <section className="sheet sheet--flush" role="tabpanel">
        {loading ? (
          <Loading>טוען הודעות…</Loading>
        ) : visible.length === 0 ? (
          <EmptyState
            title={filter === "all" ? "אין הודעות בתור" : "אין הודעות בסטטוס הזה"}
            description={
              filter === "all"
                ? "דוחות יופיעו כאן אחרי שמירת חישוב עם הכנת דוח בדואר אלקטרוני."
                : undefined
            }
          />
        ) : (
          <EmailsTable
            messages={visible}
            busy={retrying}
            onPreview={setPreviewing}
            onRetry={handleRetry}
          />
        )}
      </section>

      {previewing && (
        <EmailPreviewDialog message={previewing} onClose={() => setPreviewing(null)} />
      )}
    </>
  );
}
