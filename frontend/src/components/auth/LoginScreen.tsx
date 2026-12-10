import { useEffect, useState, type FormEvent } from "react";
import { KeyRound } from "lucide-react";
import { confirmReset, fetchResetOptions, login, requestReset, setupPassword, type ResetOptions } from "../../auth";
import { errorMessage } from "../../api";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Field } from "../ui/Field";

const MIN_LENGTH = 6;

type Mode = "login" | "forgot";

/** הגדרת סיסמה בפעם הראשונה, כניסה, ושכחתי סיסמה. אחרי הצלחה האסימון נשמר ו-AuthGate מציג את המערכת. */
export function LoginScreen({ passwordSet }: { passwordSet: boolean }) {
  const [mode, setMode] = useState<Mode>("login");

  return (
    <div className="auth-screen">
      <div className="auth-card">
        <div className="auth-icon" aria-hidden="true">
          <KeyRound size={22} />
        </div>

        {!passwordSet ? (
          <SetupForm />
        ) : mode === "login" ? (
          <LoginForm onForgot={() => setMode("forgot")} />
        ) : (
          <ForgotForm onBack={() => setMode("login")} />
        )}
      </div>
    </div>
  );
}

function useSubmit(action: () => Promise<void>, failure: string) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");

    try {
      await action();
    } catch (err) {
      setError(errorMessage(err, failure));
      setBusy(false);
    }
    // בהצלחה הרכיב יוחלף, ולכן אין צורך לאפס את busy
  };

  return { busy, error, submit };
}

function SetupForm() {
  const [password, setPassword] = useState("");
  const [repeat, setRepeat] = useState("");
  const [mismatch, setMismatch] = useState("");

  const { busy, error, submit } = useSubmit(async () => {
    await setupPassword(password);
  }, "הגדרת הסיסמה נכשלה.");

  const handle = (event: FormEvent) => {
    event.preventDefault();

    if (password !== repeat) {
      setMismatch("הסיסמאות אינן זהות.");
      return;
    }

    setMismatch("");
    void submit(event);
  };

  return (
    <form className="form-grid" onSubmit={handle}>
      <h1>הגדרת סיסמה</h1>
      <p className="auth-lead">
        כדי להגן על הנתונים, יש להגדיר סיסמה לכניסה למערכת (לפחות {MIN_LENGTH} תווים).
      </p>

      <Field label="סיסמה">
        <input className="input" type="password" autoComplete="new-password" value={password}
          onChange={(e) => setPassword(e.target.value)} minLength={MIN_LENGTH} required autoFocus />
      </Field>

      <Field label="הקלדה חוזרת של הסיסמה">
        <input className="input" type="password" autoComplete="new-password" value={repeat}
          onChange={(e) => setRepeat(e.target.value)} required />
      </Field>

      {(mismatch || error) && <Alert tone="error">{mismatch || error}</Alert>}

      <Button variant="primary" type="submit" disabled={busy}>
        {busy ? "שומר…" : "הגדרת סיסמה וכניסה"}
      </Button>
    </form>
  );
}

function LoginForm({ onForgot }: { onForgot: () => void }) {
  const [password, setPassword] = useState("");

  const { busy, error, submit } = useSubmit(async () => {
    await login(password);
  }, "הכניסה נכשלה.");

  return (
    <form className="form-grid" onSubmit={submit}>
      <h1>כניסה למערכת</h1>

      <Field label="סיסמה">
        <input className="input" type="password" autoComplete="current-password" value={password}
          onChange={(e) => setPassword(e.target.value)} required autoFocus />
      </Field>

      {error && <Alert tone="error">{error}</Alert>}

      <Button variant="primary" type="submit" disabled={busy}>
        {busy ? "נכנס…" : "כניסה"}
      </Button>

      <button type="button" className="link-button" onClick={onForgot}>
        שכחתי סיסמה
      </button>
    </form>
  );
}

function ForgotForm({ onBack }: { onBack: () => void }) {
  const [options, setOptions] = useState<ResetOptions | null>(null);
  const [loadError, setLoadError] = useState("");
  const [sent, setSent] = useState(false);
  const [sending, setSending] = useState(false);
  const [sendError, setSendError] = useState("");

  const [code, setCode] = useState("");
  const [password, setPassword] = useState("");

  // טוענים את האפשרויות רק כשהמסך נפתח
  useEffect(() => {
    let cancelled = false;

    fetchResetOptions()
      .then((result) => {
        if (!cancelled) setOptions(result);
      })
      .catch((err) => {
        if (!cancelled) setLoadError(errorMessage(err, "בדיקת אפשרויות האיפוס נכשלה."));
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const sendCode = async () => {
    setSending(true);
    setSendError("");

    try {
      await requestReset();
      setSent(true);
    } catch (err) {
      setSendError(errorMessage(err, "שליחת הקוד נכשלה."));
    } finally {
      setSending(false);
    }
  };

  const { busy, error, submit } = useSubmit(async () => {
    await confirmReset(code.trim(), password);
  }, "איפוס הסיסמה נכשל.");

  return (
    <div className="form-grid">
      <h1>שכחתי סיסמה</h1>

      {loadError && <Alert tone="error">{loadError}</Alert>}
      {!options && !loadError && <p className="auth-lead">בודק אפשרויות…</p>}

      {options?.emailAvailable && !sent && (
        <>
          <p className="auth-lead">
            אפשר לשלוח קוד איפוס לכתובת הדואר האלקטרוני של השותף הראשי ({options.maskedEmail}).
          </p>
          {sendError && <Alert tone="error">{sendError}</Alert>}
          <Button variant="primary" onClick={sendCode} disabled={sending}>
            {sending ? "שולח…" : "שליחת קוד לדואר אלקטרוני"}
          </Button>
        </>
      )}

      {options?.emailAvailable && sent && (
        <form className="form-grid" onSubmit={submit}>
          <Alert tone="success">הקוד נשלח. הוא תקף ל-15 דקות.</Alert>

          <Field label="קוד מהדואר האלקטרוני">
            <input className="input" value={code} onChange={(e) => setCode(e.target.value)}
              inputMode="numeric" autoComplete="one-time-code" dir="ltr" required autoFocus />
          </Field>

          <Field label="סיסמה חדשה" hint={`לפחות ${MIN_LENGTH} תווים`}>
            <input className="input" type="password" autoComplete="new-password" value={password}
              onChange={(e) => setPassword(e.target.value)} minLength={MIN_LENGTH} required />
          </Field>

          {error && <Alert tone="error">{error}</Alert>}

          <Button variant="primary" type="submit" disabled={busy}>
            {busy ? "שומר…" : "הגדרת סיסמה חדשה"}
          </Button>
        </form>
      )}

      {options && !options.emailAvailable && (
        <Alert tone="info" title="איפוס בדואר אלקטרוני לא זמין כרגע">
          {options.reason}
        </Alert>
      )}

      {options && (
        <details className="auth-local">
          <summary>איפוס מקומי (בלי אינטרנט)</summary>
          <ol>
            <li>
              בקובץ <code dir="ltr">appsettings.Local.json</code> בתיקיית השרת מוסיפים{" "}
              <code dir="ltr">"Auth": {"{"} "ResetPassword": true {"}"}</code>.
            </li>
            <li>מפעילים מחדש את השרת, ואז נפתח מסך להגדרת סיסמה חדשה.</li>
            <li>אחרי שהגדרת סיסמה, מחזירים את ההגדרה ל-<code dir="ltr">false</code>.</li>
          </ol>
        </details>
      )}

      <button type="button" className="link-button" onClick={onBack}>
        חזרה לכניסה
      </button>
    </div>
  );
}
