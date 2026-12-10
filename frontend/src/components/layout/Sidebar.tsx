import { useState } from "react";
import { KeyRound, LayoutDashboard, LogOut, Sparkles, Mail, Settings2, Users, type LucideIcon } from "lucide-react";
import { logout } from "../../auth";
import type { Page } from "../../types";
import { ChangePasswordDialog } from "../auth/ChangePasswordDialog";

type SidebarProps = {
  page: Page;
  onNavigate: (page: Page) => void;
};

const items: { page: Page; label: string; icon: LucideIcon }[] = [
  { page: "dashboard", label: "דף הבית", icon: LayoutDashboard },
  { page: "partners", label: "שותפים וקריאות", icon: Users },
  { page: "emails", label: "דואר אלקטרוני", icon: Mail },
  { page: "settings", label: "תעריפים", icon: Settings2 },
  { page: "agent", label: "שאל את בילס", icon: Sparkles },
];

function BrandMark() {
  return (
    <svg viewBox="0 0 28 28" width="30" height="30" aria-hidden="true">
      <defs>
        <clipPath id="brand-clip">
          <rect width="28" height="28" rx="8" />
        </clipPath>
      </defs>
      <g clipPath="url(#brand-clip)">
        <rect width="28" height="28" fill="#E39A00" />
        <path d="M28 0v28H0L28 0Z" fill="#1B73C9" />
      </g>
    </svg>
  );
}

export function Sidebar({ page, onNavigate }: SidebarProps) {
  const [changingPassword, setChangingPassword] = useState(false);

  return (
    <aside className="rail">
      <div className="rail-brand">
        <BrandMark />
        <strong>חשבונות משותפים</strong>
      </div>

      <nav className="rail-nav" aria-label="ניווט ראשי">
        {items.map(({ page: target, label, icon: Icon }) => (
          <button
            key={target}
            type="button"
            className="rail-link"
            aria-current={page === target ? "page" : undefined}
            onClick={() => onNavigate(target)}
          >
            <Icon size={19} aria-hidden="true" />
            {label}
          </button>
        ))}
      </nav>

      <div className="rail-footer">
        <button type="button" className="rail-link" onClick={() => setChangingPassword(true)}>
          <KeyRound size={19} aria-hidden="true" />
          החלפת סיסמה
        </button>
        <button type="button" className="rail-link" onClick={() => void logout()}>
          <LogOut size={19} aria-hidden="true" />
          התנתקות
        </button>
      </div>

      {changingPassword && <ChangePasswordDialog onClose={() => setChangingPassword(false)} />}
    </aside>
  );
}
