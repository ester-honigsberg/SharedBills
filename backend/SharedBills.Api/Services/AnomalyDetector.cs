using System.Globalization;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

/// <summary>קריאה בודדת כפי שנדרש לניתוח (ללא תלות במסד הנתונים).</summary>
public record ReadingPoint(
    int Id,
    int PartnerId,
    MeterType MeterType,
    DateOnly From,
    DateOnly To,
    decimal Previous,
    decimal Current,
    bool IsReplacement)
{
    public decimal Consumption => Current - Previous;

    // שני התאריכים כלולים בתקופה
    public int Days => To.DayNumber - From.DayNumber + 1;
}

public enum AnomalySeverity
{
    Info,
    Warning
}

public record AnomalyFinding(
    int ReadingId,
    int PartnerId,
    MeterType MeterType,
    AnomalySeverity Severity,
    string Code,
    string Message);

/// <summary>
/// זיהוי קריאות חריגות לפי כללים קבועים (לא מודל שפה), כך שהתוצאות ניתנות לבדיקה ולהסבר.
/// הסוכן רק מציג ומסביר את הממצאים.
/// </summary>
public static class AnomalyDetector
{
    private const int MinHistory = 2;
    private const int MaxHistory = 6;
    private const decimal HighRatio = 2m;
    private const decimal LowRatio = 0.4m;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <param name="latestOnly">true: בודק רק את הקריאה האחרונה של כל שותף ומונה. false: את כל ההיסטוריה.</param>
    public static List<AnomalyFinding> Analyze(IEnumerable<ReadingPoint> readings, bool latestOnly = true)
    {
        var findings = new List<AnomalyFinding>();

        foreach (var series in readings.GroupBy(r => (r.PartnerId, r.MeterType)))
        {
            var ordered = series.OrderBy(r => r.From).ToList();
            var start = latestOnly ? ordered.Count - 1 : 0;

            for (var i = start; i < ordered.Count; i++)
            {
                AnalyzeOne(ordered, i, findings);
            }
        }

        return findings;
    }

    private static void AnalyzeOne(List<ReadingPoint> ordered, int index, List<AnomalyFinding> findings)
    {
        var current = ordered[index];

        void Add(AnomalySeverity severity, string code, string message) =>
            findings.Add(new AnomalyFinding(
                current.Id, current.PartnerId, current.MeterType, severity, code, message));

        // ---- אין צריכה ----
        if (current.Consumption == 0)
        {
            Add(AnomalySeverity.Warning, "ZeroConsumption",
                "אין צריכה בתקופה. ייתכן שהמונה תקול או שהקריאה לא עודכנה.");
        }

        // ---- צריכה יומית חריגה לעומת התקופות הקודמות ----
        var history = ordered.Take(index).TakeLast(MaxHistory).ToList();

        if (history.Count >= MinHistory && current.Days > 0)
        {
            var averageDaily = history.Average(h => h.Consumption / h.Days);
            var daily = current.Consumption / current.Days;

            if (averageDaily > 0)
            {
                var ratio = daily / averageDaily;

                if (ratio >= HighRatio)
                {
                    Add(AnomalySeverity.Warning, "HighConsumption",
                        FormattableString.Invariant(
                            $"הצריכה היומית ({daily:0.###}) גבוהה פי {ratio:0.#} מהממוצע בתקופות הקודמות ({averageDaily:0.###}). כדאי לוודא שהקריאה נכונה ושאין נזילה או תקלה."));
                }
                else if (daily > 0 && ratio <= LowRatio)
                {
                    Add(AnomalySeverity.Info, "LowConsumption",
                        FormattableString.Invariant(
                            $"הצריכה היומית ({daily:0.###}) נמוכה משמעותית מהממוצע בתקופות הקודמות ({averageDaily:0.###}) - כ-{ratio * 100:0}% ממנו."));
                }
            }
        }

        // ---- רציפות מול התקופה הקודמת ----
        if (index > 0)
        {
            var previous = ordered[index - 1];
            var gapDays = current.From.DayNumber - previous.To.DayNumber - 1;

            if (gapDays > 0)
            {
                Add(AnomalySeverity.Info, "GapBefore",
                    FormattableString.Invariant(
                        $"יש פער של {gapDays} ימים בין סוף התקופה הקודמת ({previous.To:dd/MM/yyyy}) לתחילת התקופה הזו."));
            }
            else if (gapDays == 0 && !current.IsReplacement && current.Previous != previous.Current)
            {
                Add(AnomalySeverity.Warning, "ReadingMismatch",
                    FormattableString.Invariant(
                        $"הקריאה ההתחלתית ({current.Previous:0.###}) שונה מהקריאה שבה הסתיימה התקופה הקודמת ({previous.Current:0.###}), בלי שסומן מונה חדש."));
            }
        }
    }
}
