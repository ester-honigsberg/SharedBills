import { Pencil, Plus } from "lucide-react";
import type { Partner } from "../../types";
import { Badge } from "../ui/Badge";
import { Button, IconButton } from "../ui/Button";
import { EmptyState, Loading } from "../ui/EmptyState";

type PartnersTableProps = {
  partners: Partner[];
  loading: boolean;
  saving: boolean;
  onOpen: (partner: Partner) => void;
  onEdit: (partner: Partner) => void;
  onToggleActive: (partner: Partner) => void;
  onAdd: () => void;
};

export function PartnersTable({
  partners,
  loading,
  saving,
  onOpen,
  onEdit,
  onToggleActive,
  onAdd,
}: PartnersTableProps) {
  if (loading) return <Loading />;

  if (partners.length === 0) {
    return (
      <EmptyState
        title="עדיין לא נוספו שותפים"
        description="הוסף את השותף הראשון כדי להתחיל להזין קריאות."
        action={
          <Button variant="primary" icon={<Plus size={17} />} onClick={onAdd}>
            הוספת שותף
          </Button>
        }
      />
    );
  }

  return (
    <div className="table-scroll">
      <table className="table">
        <thead>
          <tr>
            <th>שותף</th>
            <th>דואר אלקטרוני</th>
            <th>תפקיד</th>
            <th>סטטוס</th>
            <th>
              <span className="visually-hidden">פעולות</span>
            </th>
          </tr>
        </thead>

        <tbody>
          {partners.map((partner) => (
            <tr key={partner.id} className={partner.isActive ? "" : "row-muted"}>
              <td>
                <div className="partner-cell">
                  <span className="avatar" aria-hidden="true">
                    {partner.name.charAt(0)}
                  </span>
                  <strong>{partner.name}</strong>
                </div>
              </td>

              <td dir="ltr" className="cell-start">
                {partner.email || "—"}
              </td>

              <td>
                <Badge tone={partner.isPrimary ? "strong" : "neutral"}>
                  {partner.isPrimary ? "שותף ראשי" : "שותף"}
                </Badge>
              </td>

              <td>
                <span className="status-slot">
                  <Badge tone={partner.isActive ? "success" : "muted"}>
                    {partner.isActive ? "פעיל" : "לא פעיל"}
                  </Badge>
                </span>
              </td>

              <td>
                <div className="row-actions">
                  <Button size="sm" onClick={() => onOpen(partner)}>
                    פתיחת חשבון
                  </Button>

                  <IconButton
                    label={`עריכת ${partner.name}`}
                    onClick={() => onEdit(partner)}
                    disabled={saving}
                  >
                    <Pencil size={16} />
                  </IconButton>

                  <Button
                    size="sm"
                    className="btn--fixed"
                    onClick={() => onToggleActive(partner)}
                    disabled={saving}
                  >
                    {partner.isActive ? "השבתה" : "הפעלה"}
                  </Button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
