import { Check, ShieldQuestion, X } from "lucide-react";
import type { AgentPendingApproval } from "../../types";
import { Button } from "../ui/Button";

type ApprovalCardProps = {
  approvals: AgentPendingApproval[];
  busy: boolean;
  onResolve: (approved: boolean) => void;
};

/** הפעולות שהעוזר רוצה לבצע וממתינות להחלטה. */
export function ApprovalCard({ approvals, busy, onResolve }: ApprovalCardProps) {
  return (
    <section className="approval-card" aria-label="אישור פעולה">
      <header>
        <ShieldQuestion size={18} aria-hidden="true" />
        <strong>העוזר מבקש אישור לפני שימשיך</strong>
      </header>

      <ul>
        {approvals.map((a) => (
          <li key={a.toolUseId} dir="auto">
            {a.description}
          </li>
        ))}
      </ul>

      <div className="approval-actions">
        <Button
          variant="primary"
          icon={<Check size={16} />}
          disabled={busy}
          onClick={() => onResolve(true)}
        >
          אישור
        </Button>
        <Button
          icon={<X size={16} />}
          disabled={busy}
          onClick={() => onResolve(false)}
        >
          ביטול
        </Button>
      </div>
    </section>
  );
}
