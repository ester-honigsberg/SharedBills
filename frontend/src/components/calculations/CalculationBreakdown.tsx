import { METER_TYPE, type Calculation } from "../../types";
import { formatDate, formatMoney, formatNumber } from "../../utils/format";

// תעריפים וסכומי ביניים - 4 ספרות אחרי הנקודה; רק הסה״כ לתשלום מעוגל ל-2
const price = (v: number) => formatNumber(v, 4);
const amount = (v: number) => formatMoney(v, 4);

type Row = { label: string; how?: string; value: string };

function buildRows(c: Calculation): Row[] {
  const n = c.partnerCountForAllocation;
  const measured = c.currentReading - c.previousReading;

  if (c.meterType === METER_TYPE.electricity) {
    return [
      {
        label: "תשלום בגין צריכה",
        how: `${formatNumber(measured)} קוט״ש × ${price(c.electricityPricePerKwh)}`,
        value: amount(c.consumptionAmount),
      },
      {
        label: "תשלום קבוע",
        how: `(${price(c.electricityFixedDistributionPrice)} + ${price(c.electricityFixedSupplyPrice)}) × 12 ÷ 365 × ${c.days} ימים ÷ ${n} שותפים`,
        value: amount(c.fixedAmount),
      },
      {
        label: "תשלום בגין הספק",
        how: `${price(c.electricityKvaPrice)} × ${formatNumber(c.electricityKvaQuantity)} ÷ 365 × ${c.days} ימים ÷ ${n} שותפים`,
        value: amount(c.kvaAmount),
      },
    ];
  }

  const totalConsumption = measured + c.sharedWaterDifference;

  return [
    {
      label: "צריכה פרטית",
      how: `${formatNumber(c.currentReading)} − ${formatNumber(c.previousReading)}`,
      value: `${formatNumber(measured, 4)} מ״ק`,
    },
    {
      label: "הפרש מדידה משותפת",
      how: `יחסי ל־${c.days} ימים, מחולק בין ${n} שותפים`,
      value: `${formatNumber(c.sharedWaterDifference, 4)} מ״ק`,
    },
    {
      label: "תשלום בגין צריכה",
      how: `${formatNumber(totalConsumption, 4)} מ״ק × ${price(c.waterPricePerCubicMeter)}`,
      value: amount(c.consumptionAmount),
    },
  ];
}

export function CalculationBreakdown({ calculation: c }: { calculation: Calculation }) {
  const vatPercent = formatNumber(c.vatRate * 100);

  return (
    <div>
      <dl className="calc-meta">
        <div>
          <dt>תקופה</dt>
          <dd>
            {formatDate(c.previousReadingDate)} עד {formatDate(c.currentReadingDate)}
          </dd>
        </div>
        <div>
          <dt>ימים</dt>
          <dd>{c.days}</dd>
        </div>
        <div>
          <dt>קריאות</dt>
          <dd>
            {formatNumber(c.previousReading)} עד {formatNumber(c.currentReading)}
          </dd>
        </div>
        <div>
          <dt>שותפים לחלוקה</dt>
          <dd>{c.partnerCountForAllocation}</dd>
        </div>
      </dl>

      <div className="breakdown">
        {buildRows(c).map((row) => (
          <div key={row.label} className="breakdown-row">
            <div>
              <strong>{row.label}</strong>
              {row.how && <span className="breakdown-how">{row.how}</span>}
            </div>
            <span className="breakdown-value">{row.value}</span>
          </div>
        ))}

        <div className="breakdown-row breakdown-row--sum">
          <strong>סה״כ לפני מע״מ</strong>
          <span className="breakdown-value">{amount(c.subtotalBeforeVat)}</span>
        </div>

        <div className="breakdown-row breakdown-row--sum">
          <strong>מע״מ {vatPercent}%</strong>
          <span className="breakdown-value">{amount(c.vatAmount)}</span>
        </div>

        <div className="breakdown-row breakdown-row--total">
          <strong>סה״כ לתשלום</strong>
          <span className="breakdown-value">{formatMoney(c.totalAmount)}</span>
        </div>
      </div>
    </div>
  );
}
