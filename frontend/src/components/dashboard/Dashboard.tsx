import { Mail, Settings2, Sparkles, Users, type LucideIcon } from "lucide-react";
import { usePartners } from "../../hooks/usePartners";
import { Alert } from "../ui/Alert";
import { PageHeader } from "../ui/PageHeader";
import type { Page } from "../../types";

type DashboardProps = {
  onNavigate: (page: Page) => void;
};

const shortcuts: {
  page: Page;
  title: string;
  description: string;
  icon: LucideIcon;
}[] = [
  {
    page: "partners",
    title: "שותפים וקריאות",
    description: "הוספת שותפים והזנת קריאות מונה חשמל ומים.",
    icon: Users,
  },
  {
    page: "emails",
    title: "דואר אלקטרוני",
    description: "מעקב אחר דוחות שנשלחו או ממתינים לשליחה, צפייה והדפסה.",
    icon: Mail,
  },
  {
    page: "settings",
    title: "תעריפים",
    description: "עדכון מחירי חשמל, מים ומע״מ לחישוב.",
    icon: Settings2,
  },
  {
    page: "agent",
    title: "שאל את בילס",
    description: "שאלות על הקריאות והחישובים, וזיהוי חריגות בצריכה.",
    icon: Sparkles,
  },
];

export function Dashboard({ onNavigate }: DashboardProps) {
  const { partners, loading, error } = usePartners();

  const active = partners.filter((p) => p.isActive).length;
  const primary = partners.find((p) => p.isPrimary);

  const value = (content: string | number) => (loading ? "…" : content);

  return (
    <>
      <PageHeader
        title="דף הבית"
        description="ניהול שותפים, מעקב אחר צריכה וחלוקה פשוטה של ההוצאות."
      />

      {error && <Alert tone="error">{error}</Alert>}

      <dl className="facts">
        <div>
          <dt>שותפים רשומים</dt>
          <dd>{value(partners.length)}</dd>
        </div>
        <div>
          <dt>שותפים פעילים</dt>
          <dd>{value(active)}</dd>
        </div>
        <div>
          <dt>שותף ראשי</dt>
          <dd className="facts-name">{value(primary?.name ?? "לא הוגדר")}</dd>
        </div>
      </dl>

      <section className="sheet">
        <h2 className="sheet-title">קיצורי דרך</h2>

        <ul className="shortcut-list">
          {shortcuts.map(({ page, title, description, icon: Icon }) => (
            <li key={page}>
              <button
                type="button"
                className="shortcut"
                onClick={() => onNavigate(page)}
              >
                <Icon size={20} aria-hidden="true" />
                <span>
                  <strong>{title}</strong>
                  <span>{description}</span>
                </span>
              </button>
            </li>
          ))}
        </ul>
      </section>
    </>
  );
}
