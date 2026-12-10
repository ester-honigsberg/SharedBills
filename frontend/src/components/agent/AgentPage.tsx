import { useEffect, useRef, useState, type FormEvent } from "react";
import { RotateCcw, SendHorizontal, Sparkles } from "lucide-react";
import { useAgent } from "../../hooks/useAgent";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { PageHeader } from "../ui/PageHeader";
import { ApprovalCard } from "./ApprovalCard";
import { toolLabel } from "./toolLabels";

const suggestions = [
  "אילו קריאות עדיין לא חושבו?",
  "יש חריגות בצריכה?",
  "מה התעריפים הנוכחיים?",
  "תן לי סיכום של החישובים האחרונים",
];

export function AgentPage() {
  const agent = useAgent();
  const [draft, setDraft] = useState("");
  const endRef = useRef<HTMLDivElement>(null);

  const { messages, pending, busy } = agent;

  useEffect(() => {
    endRef.current?.scrollIntoView({ block: "end" });
  }, [messages.length, pending.length, busy]);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!draft.trim()) return;
    void agent.send(draft);
    setDraft("");
  };

  const unavailable = agent.status !== null && !agent.status.configured;
  const canType = !unavailable && !busy && pending.length === 0;

  return (
    <>
      <PageHeader
        title="שאל את בילס"
        description="שאל על הקריאות והחישובים בשפה חופשית. פעולות שמשנות נתונים מתבצעות רק באישורך."
        actions={
          messages.length > 0 && (
            <Button
              size="sm"
              icon={<RotateCcw size={14} />}
              onClick={agent.reset}
              disabled={busy}
            >
              שיחה חדשה
            </Button>
          )
        }
      />

      {agent.statusError && <Alert tone="error">{agent.statusError}</Alert>}

      {unavailable && (
        <Alert tone="info" title="העוזר עדיין לא הוגדר">
          יש להוסיף מפתח Anthropic בהגדרות השרת (Agent:ApiKey) ולהפעיל אותו מחדש.
          שאר המערכת פועלת כרגיל.
        </Alert>
      )}

      <div className="chat">
        <div className="chat-log" aria-live="polite">
          {messages.length === 0 && (
            <div className="chat-empty">
              <Sparkles size={28} aria-hidden="true" />
              <p>היי, אני בילס, העוזר החכם. במה אפשר לעזור?</p>
              <div className="chat-chips">
                {suggestions.map((s) => (
                  <button
                    key={s}
                    type="button"
                    className="chip"
                    disabled={!canType}
                    onClick={() => void agent.send(s)}
                  >
                    {s}
                  </button>
                ))}
              </div>
            </div>
          )}

          {messages.map((m) => (
            <div key={m.id} className={`bubble bubble--${m.role}`}>
              {m.role === "assistant" && m.steps.length > 0 && (
                <ul className="bubble-steps">
                  {m.steps.map((s, i) => (
                    <li key={i} className={s.isError ? "is-error" : undefined}>
                      {toolLabel(s.tool)}
                      {s.isError && " (נכשל)"}
                    </li>
                  ))}
                </ul>
              )}
              <p dir="auto">{m.text}</p>
            </div>
          ))}

          {pending.length > 0 && (
            <ApprovalCard
              approvals={pending}
              busy={busy}
              onResolve={(approved) => void agent.resolve(approved)}
            />
          )}

          {busy && (
            <div className="bubble bubble--assistant bubble--typing" role="status">
              <span className="visually-hidden">העוזר חושב</span>
              <i /> <i /> <i />
            </div>
          )}

          <div ref={endRef} />
        </div>

        {agent.error && <Alert tone="error">{agent.error}</Alert>}

        <form className="chat-form" onSubmit={submit}>
          <textarea
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter" && !e.shiftKey) {
                e.preventDefault();
                e.currentTarget.form?.requestSubmit();
              }
            }}
            placeholder="כתוב הודעה…"
            aria-label="הודעה לעוזר"
            rows={1}
            maxLength={4000}
            dir="auto"
            disabled={!canType}
          />
          <Button
            type="submit"
            variant="primary"
            icon={<SendHorizontal size={16} />}
            disabled={!canType || !draft.trim()}
          >
            שליחה
          </Button>
        </form>
      </div>
    </>
  );
}
