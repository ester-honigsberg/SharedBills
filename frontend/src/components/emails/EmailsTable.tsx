import { Eye, RotateCcw } from "lucide-react";
import { EMAIL_STATUS, type EmailMessage } from "../../types";
import { formatDateTime } from "../../utils/format";
import { Badge } from "../ui/Badge";
import { Button, IconButton } from "../ui/Button";

type EmailsTableProps = {
  messages: EmailMessage[];
  busy: boolean;
  onPreview: (message: EmailMessage) => void;
  onRetry: (message: EmailMessage) => void;
};

function StatusBadge({ status }: { status: EmailMessage["status"] }) {
  if (status === EMAIL_STATUS.sent) return <Badge tone="success">נשלחה</Badge>;
  if (status === EMAIL_STATUS.failed) return <Badge tone="danger">נכשלה</Badge>;
  return <Badge tone="warning">ממתינה לשליחה</Badge>;
}

export function EmailsTable({ messages, busy, onPreview, onRetry }: EmailsTableProps) {
  return (
    <div className="table-scroll">
      <table className="table">
        <thead>
          <tr>
            <th>נמען</th>
            <th>נושא</th>
            <th>סטטוס</th>
            <th>מועד</th>
            <th>
              <span className="visually-hidden">פעולות</span>
            </th>
          </tr>
        </thead>

        <tbody>
          {messages.map((message) => (
            <tr key={message.id}>
              <td dir="ltr" className="cell-start">
                {message.toEmail}
              </td>

              <td>
                <span>{message.subject}</span>
                {message.status !== EMAIL_STATUS.sent && message.lastError && (
                  <span className="row-error" dir="auto">{message.lastError}</span>
                )}
              </td>

              <td>
                <StatusBadge status={message.status} />
                {message.status === EMAIL_STATUS.pending && message.attempts > 0 && (
                  <span className="row-error nowrap">ניסיונות שנכשלו: {message.attempts}</span>
                )}
              </td>

              <td className="num nowrap">
                {message.sentAtUtc ? (
                  <>
                    <span className="text-muted">נשלחה </span>
                    {formatDateTime(message.sentAtUtc)}
                  </>
                ) : (
                  <>
                    <span className="text-muted">נוצרה </span>
                    {formatDateTime(message.createdAtUtc)}
                  </>
                )}
              </td>

              <td>
                <div className="row-actions">
                  {message.status === EMAIL_STATUS.failed && (
                    <Button
                      size="sm"
                      icon={<RotateCcw size={15} />}
                      onClick={() => onRetry(message)}
                      disabled={busy}
                    >
                      ניסיון חוזר
                    </Button>
                  )}

                  <IconButton label="הצגת הדוח" onClick={() => onPreview(message)}>
                    <Eye size={16} />
                  </IconButton>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
