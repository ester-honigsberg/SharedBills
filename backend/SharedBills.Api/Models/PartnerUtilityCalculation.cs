
using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

public class PartnerUtilityCalculation
{
    public int Id { get; set; }

    // השותף שעבורו מתבצע החישוב
    public int PartnerId { get; set; }

    public Partner Partner { get; set; } = null!;

    // סוג הצריכה: חשמל או מים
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

    // צריכה בפועל
    public decimal Consumption =>
        CurrentReading - PreviousReading;

    // מספר הימים בתקופה
    public int Days { get; set; }

    // הפרש מים שהוקצה לשותף (רלוונטי למים בלבד)
    public decimal SharedWaterDifference { get; set; }

    // תעריפים ששימשו בחישוב - צילום מצב
    public decimal VatRate { get; set; }

    public decimal ElectricityPricePerKwh { get; set; }

    public decimal ElectricityFixedDistributionPrice { get; set; }

    public decimal ElectricityFixedSupplyPrice { get; set; }

    public decimal ElectricityKvaPrice { get; set; }

    public decimal ElectricityKvaQuantity { get; set; }

    public decimal WaterPricePerCubicMeter { get; set; }

    // מספר השותפים ששימש לחלוקת התשלומים
    public int PartnerCountForAllocation { get; set; }

    // תוצאות החישוב
    public decimal ConsumptionAmount { get; set; }

    public decimal FixedAmount { get; set; }

    public decimal KvaAmount { get; set; }

    public decimal SubtotalBeforeVat { get; set; }

    public decimal VatAmount { get; set; }

    public decimal TotalAmount { get; set; }

    // מועד ביצוע החישוב
    public DateTime CalculatedAtUtc { get; set; }
}