using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.DTOs;
using SharedBills.Api.Services;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CalculationsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly CalculationService _calculations;

    public CalculationsController(AppDbContext context, CalculationService calculations)
    {
        _context = context;
        _calculations = calculations;
    }

    // שליפת חישובים שמורים (אופציונלית לפי שותף)
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? partnerId)
    {
        var query = _context.PartnerUtilityCalculations.AsNoTracking().AsQueryable();

        if (partnerId.HasValue)
            query = query.Where(c => c.PartnerId == partnerId.Value);

        var items = await query
            .OrderByDescending(c => c.CurrentReadingDate)
            .ToListAsync();

        return Ok(items);
    }

    // תצוגה מקדימה - מחשב ולא שומר
    [HttpPost("preview")]
    public async Task<IActionResult> Preview([FromBody] CalculationRequest request)
    {
        try
        {
            return Ok(await _calculations.PreviewAsync(request.ReadingId));
        }
        catch (CalculationException ex)
        {
            return Failure(ex);
        }
    }

    // חישוב ושמירה. אם כבר קיים חישוב לאותה תקופה - הוא מתעדכן.
    // בסיום מתווסף דוח לתור המיילים (השליחה בפועל נעשית ברקע כשיש חיבור לאינטרנט).
    [HttpPost]
    public async Task<IActionResult> Calculate([FromBody] CalculationRequest request)
    {
        try
        {
            var saved = await _calculations.SaveAsync(request.ReadingId, request.SendEmail);
            return Ok(new { calculation = saved.Calculation, emails = saved.Emails });
        }
        catch (CalculationException ex)
        {
            return Failure(ex);
        }
    }

    private IActionResult Failure(CalculationException ex) =>
        ex.Kind == CalculationFailureKind.NotFound
            ? NotFound(ex.Message)
            : BadRequest(ex.Message);
}
