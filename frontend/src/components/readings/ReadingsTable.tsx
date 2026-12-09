import { Calculator, Pencil, Trash2 } from "lucide-react";
import type { Calculation, MeterReading } from "../../types";
import { formatDate, formatMoney, formatNumber } from "../../utils/format";
import { Badge } from "../ui/Badge";
import { Button, IconButton } from "../ui/Button";

type ReadingsTableProps = {
  readings: MeterReading[];
  busy: boolean;
  // החישוב השמור של קריאה (אם יש), ואם הוא עדיין מעודכן
  calculationFor: (reading: MeterReading) => { calculation: Calculation; isCurrent: boolean } | null;
  onCalculate: (reading: MeterReading) => void;
  onEdit: (reading: MeterReading) => void;
  onDelete: (reading: MeterReading) => void;
};

export function ReadingsTable({
  readings,
  busy,
  calculationFor,
  onCalculate,
  onEdit,
  onDelete,
}: ReadingsTableProps) {
  return (
    <div className="table-scroll">
      <table className="table">
        <thead>
          <tr>
            <th>מתאריך</th>
            <th>עד תאריך</th>
            <th className="num">קריאה קודמת</th>
            <th className="num">קריאה נוכחית</th>
            <th className="num">צריכה</th>
            <th>סכום לתשלום</th>
            <th>
              <span className="visually-hidden">פעולות</span>
            </th>
          </tr>
        </thead>

        <tbody>
          {readings.map((reading) => {
            const saved = calculationFor(reading);

            return (
            <tr key={reading.id}>
              <td>{formatDate(reading.previousReadingDate)}</td>
              <td>{formatDate(reading.currentReadingDate)}</td>
              <td className="num">
                <span className="cell-inline">
                  {formatNumber(reading.previousReading)}
                  {reading.isMeterReplacement && <Badge>מונה חדש</Badge>}
                </span>
              </td>
              <td className="num">{formatNumber(reading.currentReading)}</td>
              <td className="num num--strong">
                {formatNumber(reading.currentReading - reading.previousReading)}
              </td>
              <td>
                {!saved ? (
                  <span className="text-muted">—</span>
                ) : saved.isCurrent ? (
                  <strong className="num">{formatMoney(saved.calculation.totalAmount)}</strong>
                ) : (
                  <Badge tone="warning">יש לחשב מחדש</Badge>
                )}
              </td>
              <td>
                <div className="row-actions">
                  <Button
                    size="sm"
                    icon={<Calculator size={15} />}
                    onClick={() => onCalculate(reading)}
                    disabled={busy}
                  >
                    {saved ? "חישוב מחדש" : "חישוב"}
                  </Button>

                  <IconButton label="עריכת קריאה" onClick={() => onEdit(reading)} disabled={busy}>
                    <Pencil size={16} />
                  </IconButton>

                  <IconButton
                    label="מחיקת קריאה"
                    tone="danger"
                    onClick={() => onDelete(reading)}
                    disabled={busy}
                  >
                    <Trash2 size={16} />
                  </IconButton>
                </div>
              </td>
            </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
