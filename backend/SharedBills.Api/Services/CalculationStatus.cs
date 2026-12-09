using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public enum ReadingCalculationStatus
{
    /// <summary>לא חושב.</summary>
    None,

    /// <summary>חושב, והחישוב מתאים לקריאות הנוכחיות.</summary>
    Current,

    /// <summary>חושב, אבל הקריאות שונו מאז ויש לחשב מחדש.</summary>
    Stale
}

/// <summary>חישוב שמור, בצורה מצומצמת לצורך השוואה לקריאה.</summary>
public record SavedCalculationKey(
    int PartnerId,
    MeterType MeterType,
    DateOnly From,
    DateOnly To,
    decimal Previous,
    decimal Current);

public static class CalculationStatus
{
    /// <summary>אותה לוגיקה שבה משתמש הפרונט להצגת "יש לחשב מחדש".</summary>
    public static ReadingCalculationStatus For(
        ReadingPoint reading, IEnumerable<SavedCalculationKey> calculations)
    {
        var match = calculations.FirstOrDefault(c =>
            c.PartnerId == reading.PartnerId &&
            c.MeterType == reading.MeterType &&
            c.From == reading.From &&
            c.To == reading.To);

        if (match == null)
            return ReadingCalculationStatus.None;

        return match.Previous == reading.Previous && match.Current == reading.Current
            ? ReadingCalculationStatus.Current
            : ReadingCalculationStatus.Stale;
    }
}
