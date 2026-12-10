import { useEffect, useId, useRef, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { X } from "lucide-react";
import { IconButton } from "./Button";

type ModalProps = {
  title: string;
  subtitle?: string;
  onClose: () => void;
  // בזמן פעולה (שמירה/מחיקה) אי אפשר לסגור
  busy?: boolean;
  size?: "sm" | "md" | "lg";
  footer?: ReactNode;
  children: ReactNode;
};

export function Modal({
  title,
  subtitle,
  onClose,
  busy = false,
  size = "md",
  footer,
  children,
}: ModalProps) {
  const titleId = useId();
  const dialogRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    // הפוקוס עובר לחלונית, אלא אם שדה בתוכה כבר קיבל פוקוס (autoFocus)
    if (!dialogRef.current?.contains(document.activeElement)) {
      dialogRef.current?.focus();
    }
  }, []);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape" && !busy) onClose();
    };

    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [busy, onClose]);

  // מוצג ישירות תחת body, כדי שלא יירש צבעים/סגנונות מהאזור שפתח אותו (למשל הסרגל הצדדי)
  return createPortal(
    <div
      className="modal-backdrop"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget && !busy) onClose();
      }}
    >
      <div
        ref={dialogRef}
        className={`modal modal--${size}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        tabIndex={-1}
      >
        <header className="modal-header">
          <div>
            <h2 id={titleId}>{title}</h2>
            {subtitle && <p>{subtitle}</p>}
          </div>

          <IconButton label="סגירה" onClick={onClose} disabled={busy}>
            <X size={18} />
          </IconButton>
        </header>

        <div className="modal-body">{children}</div>

        {footer && <footer className="modal-footer">{footer}</footer>}
      </div>
    </div>,
    document.body
  );
}
