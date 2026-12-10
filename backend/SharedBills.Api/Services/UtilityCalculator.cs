using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public record UtilityCalculationInput(
    MeterType MeterType,
    DateOnly PreviousReadingDate,
    DateOnly CurrentReadingDate,
    decimal PreviousReading,
    decimal CurrentReading,
    int PartnerCount,
    UtilityTariffSettings Tariffs);

public record UtilityCalculationResult(
    int Days,
    decimal MeasuredConsumption,
    decimal SharedWaterDifference,
    decimal TotalConsumption,
    decimal ConsumptionAmount,
    decimal FixedAmount,
    decimal KvaAmount,
    decimal SubtotalBeforeVat,
    decimal VatAmount,
    decimal TotalAmount);

/// <summary>
/// חישוב חשבון חשמל/מים לשותף אחד. מחלקה טהורה (ללא DB) כדי שתהיה קלה לבדיקה.
/// הלוגיקה לפי מסמך "חישוב חשבונות חשמל ומים".
/// </summary>
public static class UtilityCalculator
{
    private const int DaysInYear = 365;
    private const int MonthsInYear = 12;

    public static UtilityCalculationResult Calculate(UtilityCalculationInput input)
    {
        if (input.PartnerCount < 1)
            throw new ArgumentException("מספר השותפים חייב להיות לפחות 1.");

        if (input.CurrentReadingDate < input.PreviousReadingDate)
            throw new ArgumentException("תאריך הסיום חייב להיות זהה לתאריך ההתחלה או מאוחר ממנו.");

        // שני התאריכים נכללים בתקופה: מ-1/10 עד 31/10 = 31 ימים
        var days = input.CurrentReadingDate.DayNumber - input.PreviousReadingDate.DayNumber + 1;

        var measured = input.CurrentReading - input.PreviousReading;
        if (measured < 0)
            throw new ArgumentException("הקריאה הנוכחית קטנה מהקודמת.");

        var t = input.Tariffs;

        return input.MeterType switch
        {
            MeterType.Electricity => CalculateElectricity(input, t, days, measured),
            MeterType.Water => CalculateWater(input, t, days, measured),
            _ => throw new ArgumentException("סוג מונה לא תקין.")
        };
    }

    private static UtilityCalculationResult CalculateElectricity(
        UtilityCalculationInput input, UtilityTariffSettings t, int days, decimal kwh)
    {
        // תשלום בגין צריכה = קוט"ש * מחיר לקוט"ש
        var consumptionAmount = Precise(kwh * t.ElectricityPricePerKwh);

        // תשלום קבוע: (חלוקה + אספקה) * 12 / 365 = מחיר ליום; כפול ימים, לחלק לשותפים
        var fixedPerDay =
            (t.ElectricityFixedDistributionPrice + t.ElectricityFixedSupplyPrice)
            * MonthsInYear / DaysInYear;
        var fixedAmount = Precise(fixedPerDay * days / input.PartnerCount);

        // תשלום הספק: מחיר KVA * כמות KVA / 365 = מחיר ליום; כפול ימים, לחלק לשותפים
        var kvaPerDay = t.ElectricityKvaPrice * t.ElectricityKvaQuantity / DaysInYear;
        var kvaAmount = Precise(kvaPerDay * days / input.PartnerCount);

        var subtotal = consumptionAmount + fixedAmount + kvaAmount;
        var vat = Precise(subtotal * t.VatRate);

        return new UtilityCalculationResult(
            days, kwh, 0m, kwh,
            consumptionAmount, fixedAmount, kvaAmount,
            subtotal, vat, Money(subtotal + vat));
    }

    private static UtilityCalculationResult CalculateWater(
        UtilityCalculationInput input, UtilityTariffSettings t, int days, decimal measured)
    {
        // הפרש מדידה משותפת: ההפרש לתקופת ייחוס (60 יום) * ימים / ימי ייחוס, לחלק לשותפים
        var sharedDifference =
            t.WaterSharedDifferenceFor60Days * days
            / t.WaterDifferenceReferenceDays
            / input.PartnerCount;

        var totalConsumption = measured + sharedDifference;

        var consumptionAmount = Precise(totalConsumption * t.WaterPricePerCubicMeter);
        var vat = Precise(consumptionAmount * t.VatRate);

        return new UtilityCalculationResult(
            days, measured, Math.Round(sharedDifference, 4), Math.Round(totalConsumption, 4),
            consumptionAmount, 0m, 0m,
            consumptionAmount, vat, Money(consumptionAmount + vat));
    }

    // סכומי ביניים (צריכה, קבוע, הספק, מע"מ) נשמרים ב-4 ספרות אחרי הנקודה
    private static decimal Precise(decimal value) =>
        Math.Round(value, 4, MidpointRounding.AwayFromZero);

    // רק הסה"כ הסופי לתשלום מעוגל לאגורות
    private static decimal Money(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
