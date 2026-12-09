import { useCallback, useEffect, useState } from "react";
import { apiFetch, errorMessage, isAbortError } from "../api";
import type { EmailMessage, SendNowResult } from "../types";

const REFRESH_MS = 20_000;

type LoadState = { messages: EmailMessage[]; error: string };

/** תור המיילים. מתרענן מעצמו, כי השליחה בפועל מתבצעת ברקע בשרת. */
export function useEmailOutbox() {
  const [version, setVersion] = useState(0);
  const [state, setState] = useState<LoadState | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    apiFetch("/EmailOutbox", "טעינת תור המיילים נכשלה", {
      signal: controller.signal,
    })
      .then((response) => response.json())
      .then((messages: EmailMessage[]) => setState({ messages, error: "" }))
      .catch((err) => {
        if (isAbortError(err)) return;
        // בכשל רענון נשארים עם הנתונים האחרונים שנטענו
        setState((prev) => ({
          messages: prev?.messages ?? [],
          error: errorMessage(err, "טעינת תור המיילים נכשלה."),
        }));
      });

    return () => controller.abort();
  }, [version]);

  useEffect(() => {
    const timer = setInterval(() => setVersion((v) => v + 1), REFRESH_MS);
    return () => clearInterval(timer);
  }, []);

  const reload = useCallback(() => setVersion((v) => v + 1), []);

  return {
    messages: state?.messages ?? [],
    error: state?.error ?? "",
    loading: state === null,
    reload,
  };
}

/** שליחה מיידית של ההודעות הממתינות. */
export async function sendPendingNow(): Promise<SendNowResult> {
  const response = await apiFetch("/EmailOutbox/send-now", "השליחה נכשלה", {
    method: "POST",
  });
  return response.json();
}

/** החזרת הודעה שנכשלה לתור. */
export async function retryMessage(id: number): Promise<void> {
  await apiFetch(`/EmailOutbox/${id}/retry`, "החזרת ההודעה לתור נכשלה", {
    method: "POST",
  });
}

/** גוף הדוח (HTML) של הודעה. */
export async function fetchMessageHtml(id: number): Promise<string> {
  const response = await apiFetch(
    `/EmailOutbox/${id}/preview`,
    "טעינת הדוח נכשלה"
  );
  return response.text();
}
