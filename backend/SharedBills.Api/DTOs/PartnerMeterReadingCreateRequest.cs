
using System.ComponentModel.DataAnnotations;
using SharedBills.Api.Models;

namespace SharedBills.Api.DTOs;

public class PartnerMeterReadingCreateRequest
{
    [Range(1, int.MaxValue)]
    public int PartnerId { get; set; }

    public MeterType MeterType { get; set; }

    public DateOnly PreviousReadingDate { get; set; }

    public DateOnly CurrentReadingDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PreviousReading { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CurrentReading { get; set; }

    // המונה הוחלף בתחילת התקופה (הקריאה הקודמת היא קריאת הפתיחה של המונה החדש)
    public bool IsMeterReplacement { get; set; }
}