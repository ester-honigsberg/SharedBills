import { useEffect, useState, useSyncExternalStore, type ReactNode } from "react";
import { errorMessage, isAbortError } from "../../api";
import { fetchAuthStatus } from "../../auth";
import { getToken, setToken, subscribeToken } from "../../authToken";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Loading } from "../ui/EmptyState";
import { LoginScreen } from "./LoginScreen";

type Phase =
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "ready"; passwordSet: boolean; authenticated: boolean };

/** מציג את המערכת רק אחרי כניסה. אחרת מציג הגדרת סיסמה או מסך כניסה. */
export function AuthGate({ children }: { children: ReactNode }) {
  const token = useSyncExternalStore(subscribeToken, getToken);
  const hasToken = token !== null;

  const [phase, setPhase] = useState<Phase>({ kind: "loading" });
  const [attempt, setAttempt] = useState(0);

  // בודקים מול השרת בהפעלה, וגם בכל פעם שהאסימון נוצר או נמחק
  useEffect(() => {
    const controller = new AbortController();

    fetchAuthStatus(controller.signal)
      .then((status) => {
        // אסימון שהשרת לא מכיר (למשל אחרי הפעלה מחדש שלו) נמחק
        if (!status.authenticated && getToken() !== null) setToken(null);
        setPhase({ kind: "ready", ...status });
      })
      .catch((err) => {
        if (isAbortError(err)) return;
        setPhase({ kind: "error", message: errorMessage(err, "בדיקת מצב הכניסה נכשלה.") });
      });

    return () => controller.abort();
  }, [hasToken, attempt]);

  if (phase.kind === "error") {
    return (
      <div className="auth-screen">
        <div className="auth-card">
          <Alert tone="error">{phase.message}</Alert>
          <Button onClick={() => setAttempt((n) => n + 1)}>ניסיון חוזר</Button>
        </div>
      </div>
    );
  }

  if (phase.kind === "loading" || (hasToken && !phase.authenticated)) {
    return (
      <div className="auth-screen">
        <Loading>טוען…</Loading>
      </div>
    );
  }

  if (!hasToken) {
    return <LoginScreen passwordSet={phase.passwordSet} />;
  }

  return <>{children}</>;
}
