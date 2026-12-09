import { useCallback, useEffect, useRef, useState } from "react";
import { apiFetch, errorMessage, isAbortError, jsonRequest } from "../api";
import type {
  AgentPendingApproval,
  AgentStatus,
  AgentStep,
  AgentTurn,
} from "../types";

export type ChatMessage =
  | { id: number; role: "user"; text: string }
  | { id: number; role: "assistant"; text: string; steps: AgentStep[] };

/** שיחה עם העוזר החכם. השיחה עצמה נשמרת בשרת (בזיכרון בלבד). */
export function useAgent() {
  const [status, setStatus] = useState<AgentStatus | null>(null);
  const [statusError, setStatusError] = useState("");
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [pending, setPending] = useState<AgentPendingApproval[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const conversationId = useRef<string | null>(null);
  const nextId = useRef(1);

  useEffect(() => {
    const controller = new AbortController();

    apiFetch("/agent/status", "בדיקת זמינות העוזר נכשלה", {
      signal: controller.signal,
    })
      .then((response) => response.json())
      .then((data: AgentStatus) => setStatus(data))
      .catch((err) => {
        if (isAbortError(err)) return;
        setStatusError(errorMessage(err, "בדיקת זמינות העוזר נכשלה."));
      });

    return () => controller.abort();
  }, []);

  const applyTurn = useCallback((turn: AgentTurn) => {
    conversationId.current = turn.conversationId;
    setPending(turn.pendingApprovals);

    if (turn.text) {
      const text = turn.text;
      setMessages((prev) => [
        ...prev,
        { id: nextId.current++, role: "assistant", text, steps: turn.steps },
      ]);
    }
  }, []);

  const send = useCallback(
    async (text: string) => {
      const trimmed = text.trim();
      if (!trimmed || busy || pending.length > 0) return;

      setError("");
      setBusy(true);
      setMessages((prev) => [
        ...prev,
        { id: nextId.current++, role: "user", text: trimmed },
      ]);

      try {
        const response = await apiFetch(
          "/agent/messages",
          "השליחה לעוזר נכשלה",
          jsonRequest("POST", {
            conversationId: conversationId.current,
            message: trimmed,
          })
        );
        applyTurn(await response.json());
      } catch (err) {
        setError(errorMessage(err, "השליחה לעוזר נכשלה."));
      } finally {
        setBusy(false);
      }
    },
    [busy, pending.length, applyTurn]
  );

  /** אישור או דחייה של כל הפעולות הממתינות יחד. */
  const resolve = useCallback(
    async (approved: boolean) => {
      if (busy || !conversationId.current || pending.length === 0) return;

      setError("");
      setBusy(true);

      try {
        const response = await apiFetch(
          "/agent/approvals",
          "שליחת ההחלטה נכשלה",
          jsonRequest("POST", {
            conversationId: conversationId.current,
            decisions: pending.map((p) => ({
              toolUseId: p.toolUseId,
              approved,
            })),
          })
        );
        applyTurn(await response.json());
      } catch (err) {
        setError(errorMessage(err, "שליחת ההחלטה נכשלה."));
      } finally {
        setBusy(false);
      }
    },
    [busy, pending, applyTurn]
  );

  const reset = useCallback(() => {
    const id = conversationId.current;
    conversationId.current = null;
    setMessages([]);
    setPending([]);
    setError("");

    // ניקוי בשרת הוא רק חיסכון בזיכרון, ולכן כשל בו אינו מעניין
    if (id) {
      apiFetch(`/agent/conversations/${encodeURIComponent(id)}`, "", {
        method: "DELETE",
      }).catch(() => undefined);
    }
  }, []);

  return { status, statusError, messages, pending, busy, error, send, resolve, reset };
}
