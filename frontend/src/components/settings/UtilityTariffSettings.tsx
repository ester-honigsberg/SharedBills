import { useEffect, useState } from "react";
import { Droplets, Save, SlidersHorizontal, Zap, type LucideIcon } from "lucide-react";
import type { UtilityType } from "../../types";
import { SegmentedTabs } from "../ui/UtilityTabs";
import { UTILITY_TABS, type SegmentedTab } from "../ui/tabs";
import { apiFetch, errorMessage, jsonRequest } from "../../api";
import { Alert } from "../ui/Alert";
import { Button } from "../ui/Button";
import { Loading } from "../ui/EmptyState";
import { PageHeader } from "../ui/PageHeader";

type TariffSettings = {
  id: number;
  vatRate: number;
  electricityPricePerKwh: number;
  electricityFixedDistributionPrice: number;
  electricityFixedSupplyPrice: number;
  electricityKvaPrice: number;
  electricityKvaQuantity: number;
  waterPricePerCubicMeter: number;
  waterSharedDifferenceFor60Days: number;
  waterDifferenceReferenceDays: number;
};

type NumericField = Exclude<keyof TariffSettings, "id">;

type FieldDef = { field: NumericField; label: string; unit: string; step?: string };

type TabKey = "general" | UtilityType;

type GroupDef = {
  key: TabKey;
  title: string;
  utility?: UtilityType | "general";
  icon?: LucideIcon;
  fields: FieldDef[];
};

const groups: GroupDef[] = [
  {
    key: "general",
    title: "כללי",
    utility: "general",
    icon: SlidersHorizontal,
    fields: [{ field: "vatRate", label: "שיעור מע״מ", unit: "למשל 0.18", step: "0.01" }],
  },
  {
    key: "electricity",
    title: "חשמל",
    utility: "electricity",
    icon: Zap,
    fields: [
      { field: "electricityPricePerKwh", label: "מחיר לקוט״ש", unit: "₪", step: "0.0001" },
      { field: "electricityFixedDistributionPrice", label: "תשלום קבוע לחלוקה (לחודש)", unit: "₪" },
      { field: "electricityFixedSupplyPrice", label: "תשלום קבוע לאספקה (לחודש)", unit: "₪" },
      { field: "electricityKvaPrice", label: "מחיר שנתי ליחידת KVA", unit: "₪" },
      { field: "electricityKvaQuantity", label: "כמות יחידות KVA", unit: "KVA" },
    ],
  },
  {
    key: "water",
    title: "מים",
    utility: "water",
    icon: Droplets,
    fields: [
      { field: "waterPricePerCubicMeter", label: "מחיר למ״ק", unit: "₪", step: "0.0001" },
      { field: "waterSharedDifferenceFor60Days", label: "הפרש מים ל־60 ימים", unit: "מ״ק" },
      { field: "waterDifferenceReferenceDays", label: "מספר ימי הייחוס להפרש מים", unit: "ימים", step: "1" },
    ],
  },
];

const TABS: readonly SegmentedTab<TabKey>[] = [
  { value: "general", label: "כללי", icon: SlidersHorizontal, utility: "general" },
  ...UTILITY_TABS,
];

type Message = { tone: "success" | "error"; text: string };

function UtilityTariffSettings() {
  const [settings, setSettings] = useState<TariffSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<Message | null>(null);
  const [tab, setTab] = useState<TabKey>("general");

  useEffect(() => {
    apiFetch("/UtilityTariffSettings", "שגיאה בטעינת ההגדרות")
      .then((response) => response.json())
      .then((data: TariffSettings) => setSettings(data))
      .catch((err) =>
        setMessage({ tone: "error", text: errorMessage(err, "לא ניתן לטעון את ההגדרות.") })
      )
      .finally(() => setLoading(false));
  }, []);

  const updateField = (field: NumericField, value: string) => {
    setSettings((prev) => (prev ? { ...prev, [field]: Number(value) } : prev));
  };

  const saveSettings = async () => {
    if (!settings) return;

    setSaving(true);
    setMessage(null);

    try {
      const response = await apiFetch(
        "/UtilityTariffSettings",
        "שמירת ההגדרות נכשלה",
        jsonRequest("PUT", settings)
      );

      setSettings(await response.json());
      setMessage({ tone: "success", text: "ההגדרות נשמרו." });
    } catch (err) {
      setMessage({ tone: "error", text: errorMessage(err, "אירעה שגיאה בשמירת ההגדרות.") });
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <Loading>טוען תעריפים…</Loading>;

  if (!settings) {
    return (
      <>
        <PageHeader title="תעריפים" />
        <Alert tone="error">{message?.text ?? "לא נמצאו הגדרות."}</Alert>
      </>
    );
  }

  return (
    <>
      <PageHeader
        title="תעריפים"
        description="מחירי ברירת המחדל לחישובי חשמל ומים."
        actions={
          <Button
            variant="primary"
            icon={<Save size={17} />}
            onClick={saveSettings}
            disabled={saving}
          >
            {saving ? "שומר…" : "שמירת תעריפים"}
          </Button>
        }
      />

      {message && <Alert tone={message.tone}>{message.text}</Alert>}

      <SegmentedTabs tabs={TABS} value={tab} onChange={setTab} label="סוג תעריף" />

      {groups.filter((g) => g.key === tab).map((group) => renderGroup(group, settings))}
    </>
  );

  function renderGroup(
    { title, utility, icon: Icon, fields }: GroupDef,
    current: TariffSettings
  ) {
    return (
        <section key={title} className="sheet" data-utility={utility}>
          <h2 className="sheet-title">
            {Icon && <Icon size={19} aria-hidden="true" />}
            {title}
          </h2>

          <div className="tariff-rows">
            {fields.map(({ field, label, unit, step }) => (
              <label key={field} className="tariff-row">
                <span>{label}</span>

                <span className="unit-input">
                  <input
                    className="input"
                    type="number"
                    min="0"
                    step={step ?? "0.01"}
                    value={current[field]}
                    onChange={(event) => updateField(field, event.target.value)}
                  />
                  <span className="unit">{unit}</span>
                </span>
              </label>
            ))}
          </div>
        </section>
    );
  }
}

export default UtilityTariffSettings;
