using System.Globalization;
using System.Net;
using System.Text;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public record UtilityReport(string Subject, string Html);

/// <summary>
/// בניית דוח מייל (HTML) לחישוב אחד - חשמל או מים - בסגנון המסמך "חישוב חשבונות חשמל ומים".
/// הדוח נבנה כולו מתוך רשומת החישוב השמורה (כולל צילום התעריפים), ללא גישה ל-DB.
/// </summary>
public static class UtilityReportBuilder
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static UtilityReport Build(
        PartnerUtilityCalculation c, string partnerName, string paymentInstructions)
    {
        var isElectricity = c.MeterType == MeterType.Electricity;
        var kind = isElectricity ? "חשמל" : "מים";

        var subject =
            $"חשבון {kind} - משפחת {partnerName} - {Date(c.PreviousReadingDate)} עד {Date(c.CurrentReadingDate)}";

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html dir=\"rtl\" lang=\"he\"><head><meta charset=\"utf-8\"></head>");
        sb.Append("<body style=\"font-family:Arial,sans-serif;color:#1e293b;margin:0;padding:16px;\">");
        sb.Append("<div style=\"max-width:640px;margin:auto;\">");
        sb.Append("<div style=\"text-align:left;font-size:13px;color:#64748b;\">בס\"ד</div>");
        sb.Append($"<h2 style=\"margin:8px 0;\">{kind}</h2>");
        sb.Append($"<h3 style=\"margin:0 0 16px;\">משפחת {E(partnerName)}</h3>");

        AppendSummaryTable(sb, c);

        if (isElectricity)
            AppendElectricityDetails(sb, c);
        else
            AppendWaterDetails(sb, c);

        sb.Append("<p style=\"font-size:18px;font-weight:bold;margin:20px 0 4px;\">");
        sb.Append($"סה\"כ לתשלום עבור {kind}: {Money(c.TotalAmount)}</p>");

        if (!string.IsNullOrWhiteSpace(paymentInstructions))
        {
            sb.Append("<p style=\"margin-top:20px;\">נא להעביר את התשלום בהקדם:<br>");
            sb.Append(E(paymentInstructions.Trim()).Replace("\n", "<br>"));
            sb.Append("</p>");
        }

        sb.Append("<p style=\"font-weight:bold;\">תודה רבה</p>");
        sb.Append("</div></body></html>");

        return new UtilityReport(subject, sb.ToString());
    }

    // ---------- טבלת סיכום ----------

    private static void AppendSummaryTable(StringBuilder sb, PartnerUtilityCalculation c)
    {
        sb.Append(TableStart());
        sb.Append(HeaderRow("מתאריך", "עד תאריך", "סה\"כ ימים", "קריאה קודמת", "קריאה נוכחית", "סה\"כ לתשלום"));
        sb.Append(DataRow(
            Date(c.PreviousReadingDate),
            Date(c.CurrentReadingDate),
            c.Days.ToString(Inv),
            Num(c.PreviousReading),
            Num(c.CurrentReading),
            Money(c.TotalAmount)));
        sb.Append("</table>");
    }

    // ---------- חשמל ----------

    private static void AppendElectricityDetails(StringBuilder sb, PartnerUtilityCalculation c)
    {
        var kwh = c.CurrentReading - c.PreviousReading;
        var n = c.PartnerCountForAllocation;

        var fixedPerDay =
            (c.ElectricityFixedDistributionPrice + c.ElectricityFixedSupplyPrice) * 12m / 365m;
        var kvaPerDay = c.ElectricityKvaPrice * c.ElectricityKvaQuantity / 365m;

        sb.Append("<p style=\"margin:18px 0 6px;\">");
        sb.Append($"מחיר לקוט\"ש: {Num(c.ElectricityPricePerKwh)}<br>");
        sb.Append($"סה\"כ צריכה בקוט\"ש: {Num(kwh)}<br>");
        sb.Append($"מחיר קבוע חלוקה: {Num(c.ElectricityFixedDistributionPrice)} &nbsp; ");
        sb.Append($"מחיר קבוע אספקה: {Num(c.ElectricityFixedSupplyPrice)}<br>");
        sb.Append($"מחיר ל-KVA: {Num(c.ElectricityKvaPrice)} &nbsp; ");
        sb.Append($"כמות הספק ב-KVA: {Num(c.ElectricityKvaQuantity)}");
        sb.Append("</p>");

        sb.Append(TableStart());
        sb.Append(HeaderRow("סעיף", "אופן החישוב", "החישוב בפועל", "סכום"));
        sb.Append(DataRow(
            "תשלום בגין צריכה",
            "סה\"כ קוט\"ש × מחיר לקוט\"ש",
            $"{Num(kwh)} × {Num(c.ElectricityPricePerKwh)}",
            Money(c.ConsumptionAmount)));
        sb.Append(DataRow(
            "תשלום קבוע",
            "(קבוע חלוקה + קבוע אספקה) × 12 ÷ 365 = מחיר קבוע ליום; × ימים ÷ שותפים",
            $"({Num(c.ElectricityFixedDistributionPrice)} + {Num(c.ElectricityFixedSupplyPrice)}) × 12 ÷ 365 = {PerDay(fixedPerDay)}; × {c.Days} ÷ {n}",
            Money(c.FixedAmount)));
        sb.Append(DataRow(
            "תשלום בגין הספק",
            "מחיר KVA × כמות KVA ÷ 365 = מחיר הספק ליום; × ימים ÷ שותפים",
            $"{Num(c.ElectricityKvaPrice)} × {Num(c.ElectricityKvaQuantity)} ÷ 365 = {PerDay(kvaPerDay)}; × {c.Days} ÷ {n}",
            Money(c.KvaAmount)));
        AppendTotals(sb, c);
        sb.Append("</table>");
    }

    // ---------- מים ----------

    private static void AppendWaterDetails(StringBuilder sb, PartnerUtilityCalculation c)
    {
        var measured = c.CurrentReading - c.PreviousReading;
        var totalConsumption = measured + c.SharedWaterDifference;

        sb.Append("<p style=\"margin:18px 0 6px;\">");
        sb.Append($"תעריף למ\"ק: {Num(c.WaterPricePerCubicMeter)}</p>");

        sb.Append(TableStart());
        sb.Append(HeaderRow("סעיף", "אופן החישוב", "החישוב בפועל", "סכום"));
        sb.Append(DataRow(
            "צריכה פרטית (מ\"ק)",
            "קריאה נוכחית - קריאה קודמת",
            $"{Num(c.CurrentReading)} - {Num(c.PreviousReading)}",
            Num(measured)));
        sb.Append(DataRow(
            "הפרש מדידה משותפת (מ\"ק)",
            $"הפרש המד הראשי, יחסי לימי התקופה, מחולק בין {c.PartnerCountForAllocation} שותפים",
            $"{c.Days} ימים",
            Num(c.SharedWaterDifference, 4)));
        sb.Append(DataRow(
            "סה\"כ צריכה (מ\"ק)",
            "צריכה פרטית + הפרש משותף",
            $"{Num(measured)} + {Num(c.SharedWaterDifference, 4)}",
            Num(totalConsumption, 4)));
        sb.Append(DataRow(
            "תשלום בגין צריכה",
            "סה\"כ צריכה × תעריף למ\"ק",
            $"{Num(totalConsumption, 4)} × {Num(c.WaterPricePerCubicMeter)}",
            Money(c.ConsumptionAmount)));
        AppendTotals(sb, c);
        sb.Append("</table>");
    }

    // ---------- סיכום משותף ----------

    private static void AppendTotals(StringBuilder sb, PartnerUtilityCalculation c)
    {
        sb.Append(BoldRow("סה\"כ ללא מע\"מ", "", "", Money(c.SubtotalBeforeVat)));
        sb.Append(DataRow(
            $"מע\"מ {Num(c.VatRate * 100m)}%", "", "", Money(c.VatAmount)));
        sb.Append(BoldRow("סה\"כ כולל מע\"מ", "", "", Money(c.TotalAmount)));
    }

    // ---------- עזר ----------

    private static string TableStart() =>
        "<table style=\"width:100%;border-collapse:collapse;margin-top:8px;font-size:14px;\">";

    private static string HeaderRow(params string[] cells) =>
        "<tr>" + string.Concat(cells.Select(h =>
            $"<th style=\"background:#f1f5f9;border:1px solid #cbd5e1;padding:8px;text-align:right;\">{E(h)}</th>"))
        + "</tr>";

    private static string DataRow(params string[] cells) => RowCore(cells, false);

    private static string BoldRow(params string[] cells) => RowCore(cells, true);

    private static string RowCore(string[] cells, bool bold)
    {
        var weight = bold ? "font-weight:bold;" : "";
        return "<tr>" + string.Concat(cells.Select(v =>
            $"<td style=\"border:1px solid #cbd5e1;padding:8px;{weight}\">{E(v)}</td>")) + "</tr>";
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", Inv);

    private static string Num(decimal v, int maxDecimals = 2) =>
        Math.Round(v, maxDecimals, MidpointRounding.AwayFromZero)
            .ToString("0." + new string('#', maxDecimals), Inv);

    private static string PerDay(decimal v) => Math.Round(v, 4).ToString("0.0000", Inv);

    private static string Money(decimal v) => v.ToString("#,##0.00", Inv) + " ₪";
}
