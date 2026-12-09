
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;
using SharedBills.Api.DTOs;
using SharedBills.Api.Services;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PartnerMeterReadingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PartnerMeterReadingsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? partnerId,
        [FromQuery] MeterType? meterType)
    {
        var query = _context.PartnerMeterReadings
            .AsNoTracking()
            .AsQueryable();

        if (partnerId.HasValue)
            query = query.Where(r => r.PartnerId == partnerId.Value);

        if (meterType.HasValue)
            query = query.Where(r => r.MeterType == meterType.Value);

        var readings = await query
            .OrderByDescending(r => r.CurrentReadingDate)
            .ToListAsync();

        return Ok(readings);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var reading = await _context.PartnerMeterReadings
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reading == null)
            return NotFound();

        return Ok(reading);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] PartnerMeterReadingCreateRequest request)
    {
        var validationResult = await ValidateReadingRequest(request);

        if (validationResult != null)
            return validationResult;

        var reading = new PartnerMeterReading
        {
            PartnerId = request.PartnerId,
            MeterType = request.MeterType,
            PreviousReadingDate = request.PreviousReadingDate,
            CurrentReadingDate = request.CurrentReadingDate,
            PreviousReading = request.PreviousReading,
            CurrentReading = request.CurrentReading,
            IsMeterReplacement = request.IsMeterReplacement,
            CreatedAtUtc = DateTime.UtcNow
        };

        _context.PartnerMeterReadings.Add(reading);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = reading.Id },
            reading);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] PartnerMeterReadingCreateRequest request)
    {
        var reading = await _context.PartnerMeterReadings
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reading == null)
            return NotFound("הרשומה לא נמצאה.");

        // בבדיקות לא נכלול את הרשומה שאותה מעדכנים.
        var validationResult = await ValidateReadingRequest(
            request,
            excludedReadingId: id);

        if (validationResult != null)
            return validationResult;

        reading.PartnerId = request.PartnerId;
        reading.MeterType = request.MeterType;
        reading.PreviousReadingDate = request.PreviousReadingDate;
        reading.CurrentReadingDate = request.CurrentReadingDate;
        reading.PreviousReading = request.PreviousReading;
        reading.CurrentReading = request.CurrentReading;
        reading.IsMeterReplacement = request.IsMeterReplacement;

        // CreatedAtUtc נשאר ללא שינוי.

        await _context.SaveChangesAsync();

        return Ok(reading);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var reading = await _context.PartnerMeterReadings
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reading == null)
            return NotFound("הרשומה לא נמצאה.");

        _context.PartnerMeterReadings.Remove(reading);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<IActionResult?> ValidateReadingRequest(
        PartnerMeterReadingCreateRequest request,
        int? excludedReadingId = null)
    {
        // בדיקת סוג מונה
        if (!Enum.IsDefined(typeof(MeterType), request.MeterType))
            return BadRequest("סוג מונה לא תקין.");

        // בדיקת מזהה שותף
        if (request.PartnerId <= 0)
            return BadRequest("יש לבחור שותף תקין.");

        // בדיקת תאריכים
        if (request.PreviousReadingDate == default ||
            request.CurrentReadingDate == default)
        {
            return BadRequest("יש להזין את שני תאריכי הקריאה.");
        }

        // בדיקה שהשותף קיים
        var partnerExists = await _context.Partners
            .AnyAsync(p => p.Id == request.PartnerId);

        if (!partnerExists)
            return BadRequest("השותף לא נמצא.");

        // טעינת הקריאות הקיימות לאותו שותף ולאותו סוג מונה.
        // בעדכון מוציאים מהבדיקה את הרשומה שאותה מעדכנים.
        var existingQuery = _context.PartnerMeterReadings
            .Where(r =>
                r.PartnerId == request.PartnerId &&
                r.MeterType == request.MeterType);

        if (excludedReadingId.HasValue)
        {
            existingQuery = existingQuery
                .Where(r => r.Id != excludedReadingId.Value);
        }

        var existingReadings = await existingQuery
            .OrderBy(r => r.PreviousReadingDate)
            .ToListAsync();

        // חפיפה, רציפות ובדיקות קריאות מול הקריאות הקיימות
        var error = MeterReadingValidator.Validate(
            new MeterReadingInput(
                request.PreviousReadingDate,
                request.CurrentReadingDate,
                request.PreviousReading,
                request.CurrentReading,
                request.IsMeterReplacement),
            existingReadings);

        if (error != null)
        {
            return error.Kind == ReadingValidationKind.Conflict
                ? Conflict(error.Message)
                : BadRequest(error.Message);
        }

        return null;
    }
}