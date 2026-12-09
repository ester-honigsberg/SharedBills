using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.DTOs;

public class CalculationRequest
{
    // הקריאה (PartnerMeterReading) שעליה מחשבים
    [Range(1, int.MaxValue)]
    public int ReadingId { get; set; }

    // האם להכין דוח מייל לשותף הראשי ולשותף שחושב (ברירת מחדל: כן)
    public bool SendEmail { get; set; } = true;
}
