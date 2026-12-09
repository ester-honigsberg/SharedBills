import { useState } from "react";
import { ArrowRight, Droplets, Plus, Zap } from "lucide-react";
import { errorMessage } from "../../api";
import { findCalculation, useCalculations } from "../../hooks/useCalculations";
import { deleteReading, useMeterReadings } from "../../hooks/useMeterReadings";
import { addDays } from "../../utils/format";
import { UTILITY_LABEL, type MeterReading, type Partner, type UtilityType } from "../../types";
import { CalculationDialog } from "../calculations/CalculationDialog";
import { Alert } from "../ui/Alert";
import { Badge } from "../ui/Badge";
import { Button } from "../ui/Button";
import { EmptyState, Loading } from "../ui/EmptyState";
import { PageHeader } from "../ui/PageHeader";
import { DeleteReadingDialog } from "./DeleteReadingDialog";
import { ReadingFormDialog } from "./ReadingFormDialog";
import { ReadingsTable } from "./ReadingsTable";

type PartnerDetailsProps = {
  partner: Partner;
  onBack: () => void;
};

type FormDialog = { reading?: MeterReading } | null;

const utilityTabs: { utility: UtilityType; icon: typeof Zap }[] = [
  { utility: "electricity", icon: Zap },
  { utility: "water", icon: Droplets },
];

function PartnerDetails({ partner, onBack }: PartnerDetailsProps) {
  const [utility, setUtility] = useState<UtilityType>("electricity");
  const { readings, loading, loadError, reload } = useMeterReadings(partner.id, utility);

  const { calculations, reload: reloadCalculations } = useCalculations(partner.id);
  const [calcReading, setCalcReading] = useState<MeterReading | null>(null);

  const [formDialog, setFormDialog] = useState<FormDialog>(null);
  const [pendingDelete, setPendingDelete] = useState<MeterReading | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState("");
  const [notice, setNotice] = useState("");

  const label = UTILITY_LABEL[utility];

  // הקריאות ממוינות מהחדשה לישנה: ההצעה לתקופה הבאה נגזרת מהאחרונה
  const latest = readings[0];
  const suggestion = latest
    ? {
        previousDate: addDays(latest.currentReadingDate, 1),
        previousReading: latest.currentReading,
      }
    : undefined;

  const changeUtility = (next: UtilityType) => {
    setUtility(next);
    setNotice("");
  };

  const openForm = (reading?: MeterReading) => {
    setNotice("");
    setFormDialog({ reading });
  };

  const handleSaved = (message: string) => {
    setFormDialog(null);
    setNotice(message);
    reload();
  };

  const askDelete = (reading: MeterReading) => {
    setNotice("");
    setDeleteError("");
    setPendingDelete(reading);
  };

  const confirmDelete = async () => {
    if (!pendingDelete) return;

    setDeleting(true);
    setDeleteError("");

    try {
      await deleteReading(pendingDelete.id);
      setPendingDelete(null);
      setNotice("הקריאה נמחקה.");
      reload();
    } catch (err) {
      setDeleteError(errorMessage(err, "אירעה שגיאה במחיקת הקריאה."));
    } finally {
      setDeleting(false);
    }
  };

  return (
    <>
      <Button variant="ghost" size="sm" icon={<ArrowRight size={17} />} onClick={onBack}>
        חזרה לשותפים
      </Button>

      <PageHeader
        title={partner.name}
        meta={
          <>
            <Badge tone={partner.isPrimary ? "strong" : "neutral"}>
              {partner.isPrimary ? "שותף ראשי" : "שותף"}
            </Badge>
            <Badge tone={partner.isActive ? "success" : "muted"}>
              {partner.isActive ? "פעיל" : "לא פעיל"}
            </Badge>
            {partner.email && <span dir="ltr">{partner.email}</span>}
          </>
        }
      />

      <div className="segmented" role="tablist" aria-label="סוג מונה">
        {utilityTabs.map(({ utility: tab, icon: Icon }) => (
          <button
            key={tab}
            type="button"
            role="tab"
            data-utility={tab}
            aria-selected={utility === tab}
            className="segmented-tab"
            onClick={() => changeUtility(tab)}
          >
            <Icon size={17} aria-hidden="true" />
            {UTILITY_LABEL[tab]}
          </button>
        ))}
      </div>

      <section className="sheet sheet--flush" data-utility={utility} role="tabpanel">
        <div className="sheet-head">
          <div>
            <h2 className="sheet-title">קריאות מונה {label}</h2>
            <p className="sheet-note">היסטוריית הקריאות של {partner.name}</p>
          </div>

          <Button
            variant="primary"
            icon={<Plus size={17} />}
            onClick={() => openForm()}
            disabled={deleting}
          >
            הוספת קריאה
          </Button>
        </div>

        {notice && (
          <div className="sheet-alert">
            <Alert tone="success">{notice}</Alert>
          </div>
        )}

        {loading ? (
          <Loading>טוען קריאות…</Loading>
        ) : loadError ? (
          <div className="sheet-alert">
            <Alert tone="error" title="שגיאה בטעינת הנתונים">
              {loadError}
            </Alert>
          </div>
        ) : readings.length === 0 ? (
          <EmptyState
            title={`עדיין אין קריאות ${label}`}
            description="הוסיפי קריאה כדי שתהיה אפשרות לחשב את החשבון."
          />
        ) : (
          <ReadingsTable
            readings={readings}
            busy={deleting}
            calculationFor={(reading) => findCalculation(calculations, reading)}
            onCalculate={setCalcReading}
            onEdit={openForm}
            onDelete={askDelete}
          />
        )}
      </section>

      {calcReading && (
        <CalculationDialog
          partner={partner}
          utility={utility}
          reading={calcReading}
          onSaved={reloadCalculations}
          onClose={() => setCalcReading(null)}
        />
      )}

      {formDialog && (
        <ReadingFormDialog
          partnerId={partner.id}
          partnerName={partner.name}
          utility={utility}
          reading={formDialog.reading}
          suggestion={suggestion}
          onSaved={handleSaved}
          onClose={() => setFormDialog(null)}
        />
      )}

      {pendingDelete && (
        <DeleteReadingDialog
          reading={pendingDelete}
          deleting={deleting}
          error={deleteError}
          onConfirm={confirmDelete}
          onClose={() => setPendingDelete(null)}
        />
      )}
    </>
  );
}

export default PartnerDetails;
