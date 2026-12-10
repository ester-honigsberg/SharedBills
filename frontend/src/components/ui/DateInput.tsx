import { useRef, useState } from "react";
import { CalendarDays } from "lucide-react";
import { isoToDisplay, parseDateText } from "../../utils/dateInput";

type DateInputProps = {
  /** yyyy-MM-dd, או מחרוזת ריקה */
  value: string;
  onChange: (iso: string) => void;
  autoFocus?: boolean;
  disabled?: boolean;
};

const HELP = "אפשר להקליד תאריך (10/12/2026) או קיצור: ‎-0‎ להיום, ‎-3‎ לפני שלושה ימים";

/**
 * שדה תאריך שמאפשר הקלדה חופשית וקיצורים יחסיים (‎-0‎, ‎-3‎ וכו'),
 * עם כפתור לפתיחת לוח שנה.
 */
export function DateInput({ value, onChange, autoFocus, disabled }: DateInputProps) {
  const [text, setText] = useState(() => isoToDisplay(value));
  const [invalid, setInvalid] = useState(false);
  const pickerRef = useRef<HTMLInputElement>(null);

  const [syncedValue, setSyncedValue] = useState(value);

  // עדכון התצוגה כשהערך משתנה מבחוץ, בלי לדרוס את מה שהמשתמש באמצע הקלדה
  if (value !== syncedValue) {
    setSyncedValue(value);
    if (parseDateText(text) !== value && !(value === "" && invalid)) setText(isoToDisplay(value));
  }

  const commit = () => {
    if (!text.trim()) {
      setInvalid(false);
      if (value) onChange("");
      return;
    }

    const iso = parseDateText(text);
    if (iso) {
      setInvalid(false);
      setText(isoToDisplay(iso));
      if (iso !== value) onChange(iso);
    } else {
      setInvalid(true);
      if (value) onChange("");
    }
  };

  const openPicker = () => {
    const picker = pickerRef.current;
    if (!picker) return;
    try {
      picker.showPicker();
    } catch {
      picker.focus();
    }
  };

  return (
    <span className="date-input">
      <input
        className="input"
        type="text"
        inputMode="text"
        dir="ltr"
        placeholder="dd/mm/yyyy"
        title={HELP}
        value={text}
        aria-invalid={invalid || undefined}
        autoFocus={autoFocus}
        disabled={disabled}
        onChange={(e) => {
          setText(e.target.value);
          setInvalid(false);
          // תאריך מלא מתעדכן מיד; קיצורים (‎-3‎) מתפענחים ביציאה מהשדה או ב-Enter
          const iso = /^[-+]/.test(e.target.value.trim()) ? null : parseDateText(e.target.value);
          if (iso && iso !== value) onChange(iso);
        }}
        onBlur={commit}
        onKeyDown={(e) => {
          if (e.key === "Enter") commit();
        }}
      />

      <button
        type="button"
        className="date-input__btn"
        tabIndex={-1}
        aria-label="בחירה מלוח שנה"
        title="בחירה מלוח שנה"
        onClick={openPicker}
        disabled={disabled}
      >
        <CalendarDays size={17} />
      </button>

      <input
        ref={pickerRef}
        className="date-input__picker"
        type="date"
        tabIndex={-1}
        aria-hidden="true"
        value={value}
        onChange={(e) => {
          setInvalid(false);
          setText(isoToDisplay(e.target.value));
          onChange(e.target.value);
        }}
      />
    </span>
  );
}
