using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

public class PartnerMeterReading
{
    public int Id { get; set; }

    // השותף שאליו שייך המונה
    public int PartnerId { get; set; }

    public Partner Partner { get; set; } = null!;

    // סוג המונה: חשמל או מים
    public MeterType MeterType { get; set; }

    // תאריך הקריאה הקודמת
    public DateOnly PreviousReadingDate { get; set; }

    // תאריך הקריאה הנוכחית
    public DateOnly CurrentReadingDate { get; set; }

    // קריאה קודמת
    [Range(0, double.MaxValue)]
    public decimal PreviousReading { get; set; }

    // קריאה נוכחית
    [Range(0, double.MaxValue)]
    public decimal CurrentReading { get; set; }

    // האם המונה הוחלף בתחילת התקופה (מונה חדש).
    // כשהערך true, הקריאה הקודמת היא הקריאה ההתחלתית של המונה החדש,
    // ולכן לא מבצעים עליה בדיקות רציפות מול התקופה הקודמת.
    public bool IsMeterReplacement { get; set; }

    // הפרש הצריכה בין הקריאות
    public decimal Consumption => CurrentReading - PreviousReading;

    // מועד יצירת הרשומה
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum MeterType
{
    Electricity = 1,
    Water = 2
}