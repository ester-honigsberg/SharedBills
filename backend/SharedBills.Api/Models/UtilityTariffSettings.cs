
using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

public class UtilityTariffSettings
{
    public int Id { get; set; }

    // שיעור המע"מ, לדוגמה 18%
    public decimal VatRate { get; set; } = 0.18m;

    // ===== תעריפי חשמל =====

    // מחיר לקוט"ש
    public decimal ElectricityPricePerKwh { get; set; }

    // תשלום קבוע לחלוקה - לחודש (בחישוב מוכפל ב-12 ומחולק ל-365 לקבלת מחיר ליום)
    public decimal ElectricityFixedDistributionPrice { get; set; }

    // תשלום קבוע לאספקה - לחודש (בחישוב מוכפל ב-12 ומחולק ל-365 לקבלת מחיר ליום)
    public decimal ElectricityFixedSupplyPrice { get; set; }

    // מחיר שנתי ליחידת KVA
    public decimal ElectricityKvaPrice { get; set; }

    // כמות יחידות KVA
    public decimal ElectricityKvaQuantity { get; set; }

    // ===== תעריפי מים =====

    // מחיר למ"ק מים
    public decimal WaterPricePerCubicMeter { get; set; }

    // הפרש מים רגיל לתקופה של 60 ימים
    public decimal WaterSharedDifferenceFor60Days { get; set; } = 0.8m;

    // מספר ימי הייחוס לחישוב הפרש המים
    public int WaterDifferenceReferenceDays { get; set; } = 60;
}