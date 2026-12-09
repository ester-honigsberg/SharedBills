using System.Globalization;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public enum ReadingValidationKind
{
    BadRequest,
    Conflict
}

public record ReadingValidationError(ReadingValidationKind Kind, string Message);

public record MeterReadingInput(
    DateOnly PreviousReadingDate,
    DateOnly CurrentReadingDate,
    decimal PreviousReading,
    decimal CurrentReading,
    bool IsMeterReplacement);

/// <summary>
/// בדיקות תקינות לקריאת מונה חדשה/מעודכנת מול הקריאות הקיימות של אותו שותף ואותו סוג מונה.
/// מחלקה טהורה (ללא DB) כדי שתהיה קלה לבדיקה.
///
/// כללי הטווח: שני התאריכים (מתאריך ועד תאריך) נכללים בתקופה.
/// לכן תקופות עוקבות לא חולקות תאריך, ותקופה חדשה מתחילה ביום שאחרי סיום הקודמת.
/// </summary>
public static class MeterReadingValidator
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static ReadingValidationError? Validate(
        MeterReadingInput input,
        IEnumerable<PartnerMeterReading> existingReadings)
    {
        // ---- בדיקות על הקריאה עצמה ----
        if (input.CurrentReadingDate < input.PreviousReadingDate)
        {
            return Bad("תאריך הסיום חייב להיות זהה לתאריך ההתחלה או מאוחר ממנו.");
        }

        if (input.PreviousReading < 0 || input.CurrentReading < 0)
        {
            return Bad("ערכי הקריאות אינם יכולים להיות שליליים.");
        }

        if (input.CurrentReading < input.PreviousReading)
        {
            return Bad("הקריאה הנוכחית לא יכולה להיות קטנה מהקריאה הקודמת.");
        }

        var existing = existingReadings
            .OrderBy(r => r.PreviousReadingDate)
            .ToList();

        // ---- חפיפה בין טווחים (שני הקצוות כלולים) ----
        var overlapping = existing.FirstOrDefault(r =>
            input.PreviousReadingDate <= r.CurrentReadingDate &&
            input.CurrentReadingDate >= r.PreviousReadingDate);

        if (overlapping != null)
        {
            return new ReadingValidationError(
                ReadingValidationKind.Conflict,
                $"התקופה חופפת לתקופה שכבר קיימת ({Date(overlapping.PreviousReadingDate)} עד " +
                $"{Date(overlapping.CurrentReadingDate)}). שני התאריכים נכללים בתקופה, " +
                "ולכן תקופה חדשה צריכה להתחיל ביום שאחרי סיום התקופה הקודמת.");
        }

        // ---- רציפות מול התקופה הקודמת ----
        // כשהוחלף מונה, הקריאה הקודמת היא קריאת הפתיחה של המונה החדש ולכן אין בדיקה.
        var earlier = existing
            .Where(r => r.CurrentReadingDate < input.PreviousReadingDate)
            .OrderByDescending(r => r.CurrentReadingDate)
            .FirstOrDefault();

        if (earlier != null && !input.IsMeterReplacement)
        {
            if (input.PreviousReading < earlier.CurrentReading)
            {
                return Bad(
                    $"הקריאה הקודמת ({Num(input.PreviousReading)}) נמוכה מהקריאה האחרונה שנרשמה " +
                    $"בתאריך {Date(earlier.CurrentReadingDate)} ({Num(earlier.CurrentReading)}). " +
                    "אם הוחלף מונה, יש לסמן \"מונה חדש\".");
            }

            var adjacent = earlier.CurrentReadingDate.AddDays(1) == input.PreviousReadingDate;

            if (adjacent && input.PreviousReading != earlier.CurrentReading)
            {
                return Bad(
                    "הקריאה הקודמת חייבת להיות זהה לקריאה הנוכחית בתקופה הקודמת: " +
                    $"{Num(earlier.CurrentReading)}.");
            }
        }

        // ---- רציפות מול התקופה הבאה ----
        // אם התקופה הבאה מסומנת כמונה חדש, הקריאות שלה אינן קשורות לקריאה הנוכחית.
        var later = existing
            .Where(r => r.PreviousReadingDate > input.CurrentReadingDate)
            .OrderBy(r => r.PreviousReadingDate)
            .FirstOrDefault();

        if (later != null && !later.IsMeterReplacement)
        {
            if (input.CurrentReading > later.PreviousReading)
            {
                return Bad(
                    $"הקריאה הנוכחית ({Num(input.CurrentReading)}) גבוהה מהקריאה ההתחלתית " +
                    $"בתקופה שאחריה ({Num(later.PreviousReading)}, מתאריך {Date(later.PreviousReadingDate)}). " +
                    "אם הוחלף מונה, יש לסמן \"מונה חדש\" בתקופה שאחריה.");
            }

            var adjacent = input.CurrentReadingDate.AddDays(1) == later.PreviousReadingDate;

            if (adjacent && input.CurrentReading != later.PreviousReading)
            {
                return Bad(
                    "הקריאה הנוכחית חייבת להיות זהה לקריאה הקודמת בתקופה הבאה: " +
                    $"{Num(later.PreviousReading)}.");
            }
        }

        return null;
    }

    private static ReadingValidationError Bad(string message) =>
        new(ReadingValidationKind.BadRequest, message);

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", Inv);

    private static string Num(decimal v) => v.ToString("0.####", Inv);
}
