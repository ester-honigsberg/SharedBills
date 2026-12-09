using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public enum CalculationFailureKind
{
    NotFound,
    BadRequest
}

/// <summary>כשל צפוי בחישוב (קריאה לא קיימת, אין תעריפים וכו'). ההודעה בעברית וניתנת להצגה למשתמשת.</summary>
public class CalculationException : Exception
{
    public CalculationFailureKind Kind { get; }

    public CalculationException(CalculationFailureKind kind, string message) : base(message)
    {
        Kind = kind;
    }
}

public record SavedCalculation(PartnerUtilityCalculation Calculation, EnqueueResult? Emails);

/// <summary>
/// חישוב חשבון לקריאה: תצוגה מקדימה ושמירה. משותף לקונטרולר ולסוכן ה-AI,
/// כך שיש רק מקום אחד שבו מחושבים סכומים.
/// </summary>
public class CalculationService
{
    private readonly AppDbContext _db;
    private readonly EmailOutboxService _emailOutbox;

    public CalculationService(AppDbContext db, EmailOutboxService emailOutbox)
    {
        _db = db;
        _emailOutbox = emailOutbox;
    }

    /// <summary>מחשב ולא שומר.</summary>
    public async Task<PartnerUtilityCalculation> PreviewAsync(int readingId, CancellationToken ct = default)
    {
        var context = await BuildContextAsync(readingId, ct);
        return ToCalculation(context);
    }

    /// <summary>
    /// מחשב ושומר. חישוב קיים לאותה תקופה מוחלף.
    /// כשביקשו דוח - נוסף לתור המיילים (השליחה בפועל נעשית ברקע).
    /// </summary>
    public async Task<SavedCalculation> SaveAsync(
        int readingId, bool sendEmail, CancellationToken ct = default)
    {
        var context = await BuildContextAsync(readingId, ct);
        var entity = ToCalculation(context);

        var existing = await _db.PartnerUtilityCalculations.FirstOrDefaultAsync(c =>
            c.PartnerId == entity.PartnerId &&
            c.MeterType == entity.MeterType &&
            c.PreviousReadingDate == entity.PreviousReadingDate &&
            c.CurrentReadingDate == entity.CurrentReadingDate, ct);

        if (existing != null)
            _db.PartnerUtilityCalculations.Remove(existing);

        _db.PartnerUtilityCalculations.Add(entity);
        await _db.SaveChangesAsync(ct);

        EnqueueResult? emails = null;

        if (sendEmail)
            emails = await _emailOutbox.EnqueueReportAsync(entity, ct);

        return new SavedCalculation(entity, emails);
    }

    // ---------- עזר ----------

    private record CalcContext(
        PartnerMeterReading Reading,
        UtilityTariffSettings Tariffs,
        int PartnerCount);

    private async Task<CalcContext> BuildContextAsync(int readingId, CancellationToken ct)
    {
        var reading = await _db.PartnerMeterReadings
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == readingId, ct);

        if (reading == null)
            throw new CalculationException(CalculationFailureKind.NotFound, "הקריאה לא נמצאה.");

        var tariffs = await _db.UtilityTariffSettings
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync(ct);

        if (tariffs == null)
            throw new CalculationException(
                CalculationFailureKind.BadRequest,
                "לא הוגדרו תעריפים. יש להגדיר תעריפים לפני חישוב.");

        // מספר השותפים לחלוקה = השותפים הפעילים
        var partnerCount = await _db.Partners.CountAsync(p => p.IsActive, ct);

        if (partnerCount < 1)
            throw new CalculationException(
                CalculationFailureKind.BadRequest, "אין שותפים פעילים לחלוקה.");

        return new CalcContext(reading, tariffs, partnerCount);
    }

    private static PartnerUtilityCalculation ToCalculation(CalcContext c)
    {
        UtilityCalculationResult result;

        try
        {
            result = UtilityCalculator.Calculate(new UtilityCalculationInput(
                c.Reading.MeterType,
                c.Reading.PreviousReadingDate,
                c.Reading.CurrentReadingDate,
                c.Reading.PreviousReading,
                c.Reading.CurrentReading,
                c.PartnerCount,
                c.Tariffs));
        }
        catch (ArgumentException ex)
        {
            throw new CalculationException(CalculationFailureKind.BadRequest, ex.Message);
        }

        var t = c.Tariffs;

        return new PartnerUtilityCalculation
        {
            PartnerId = c.Reading.PartnerId,
            MeterType = c.Reading.MeterType,
            PreviousReadingDate = c.Reading.PreviousReadingDate,
            CurrentReadingDate = c.Reading.CurrentReadingDate,
            PreviousReading = c.Reading.PreviousReading,
            CurrentReading = c.Reading.CurrentReading,
            Days = result.Days,
            SharedWaterDifference = result.SharedWaterDifference,

            // צילום מצב של התעריפים
            VatRate = t.VatRate,
            ElectricityPricePerKwh = t.ElectricityPricePerKwh,
            ElectricityFixedDistributionPrice = t.ElectricityFixedDistributionPrice,
            ElectricityFixedSupplyPrice = t.ElectricityFixedSupplyPrice,
            ElectricityKvaPrice = t.ElectricityKvaPrice,
            ElectricityKvaQuantity = t.ElectricityKvaQuantity,
            WaterPricePerCubicMeter = t.WaterPricePerCubicMeter,
            PartnerCountForAllocation = c.PartnerCount,

            ConsumptionAmount = result.ConsumptionAmount,
            FixedAmount = result.FixedAmount,
            KvaAmount = result.KvaAmount,
            SubtotalBeforeVat = result.SubtotalBeforeVat,
            VatAmount = result.VatAmount,
            TotalAmount = result.TotalAmount,
            CalculatedAtUtc = DateTime.UtcNow
        };
    }
}
