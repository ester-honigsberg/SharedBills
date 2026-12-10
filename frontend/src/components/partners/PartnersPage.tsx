import { useState } from "react";
import { Plus } from "lucide-react";
import { usePartners } from "../../hooks/usePartners";
import type { Partner } from "../../types";
import PartnerDetails from "../readings/PartnerDetails";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { PageHeader } from "../ui/PageHeader";
import { PartnerFormDialog } from "./PartnerFormDialog";
import { PartnersTable } from "./PartnersTable";

type DialogState = { mode: "add" } | { mode: "edit"; partner: Partner } | null;

export function PartnersPage() {
  const {
    partners,
    loading,
    saving,
    error,
    clearError,
    addPartner,
    updatePartner,
    toggleActive,
  } = usePartners();

  const [selected, setSelected] = useState<Partner | null>(null);
  const [dialog, setDialog] = useState<DialogState>(null);

  if (selected) {
    return <PartnerDetails partner={selected} onBack={() => setSelected(null)} />;
  }

  const openDialog = (state: DialogState) => {
    clearError();
    setDialog(state);
  };

  return (
    <>
      <PageHeader
        title="שותפים וקריאות"
        description="השותפים הרשומים במערכת. פתיחת חשבון מציגה את קריאות השותף."
        actions={
          <Button
            variant="primary"
            icon={<Plus size={17} />}
            onClick={() => openDialog({ mode: "add" })}
          >
            הוספת שותף
          </Button>
        }
      />

      {error && !dialog && <Alert tone="error">{error}</Alert>}

      <section className="sheet sheet--flush">
        <PartnersTable
          partners={partners}
          loading={loading}
          saving={saving}
          onOpen={setSelected}
          onEdit={(partner) => openDialog({ mode: "edit", partner })}
          onToggleActive={toggleActive}
          onAdd={() => openDialog({ mode: "add" })}
        />
      </section>

      {dialog && (
        <PartnerFormDialog
          partner={dialog.mode === "edit" ? dialog.partner : undefined}
          currentPrimary={partners.find(
            (p) => p.isPrimary && (dialog.mode === "add" || p.id !== dialog.partner.id)
          )}
          saving={saving}
          error={error}
          onClose={() => setDialog(null)}
          onSubmit={(values) =>
            dialog.mode === "edit"
              ? updatePartner(dialog.partner, {
                  name: values.name,
                  email: values.email,
                  isPrimary: values.isPrimary,
                  bankDetails: values.bankDetails,
                })
              : addPartner({ ...values, isActive: true })
          }
        />
      )}
    </>
  );
}
