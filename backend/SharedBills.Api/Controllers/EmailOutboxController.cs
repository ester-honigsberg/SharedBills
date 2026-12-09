using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;
using SharedBills.Api.Services;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmailOutboxController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly EmailOutboxProcessor _processor;

    public EmailOutboxController(AppDbContext context, EmailOutboxProcessor processor)
    {
        _context = context;
        _processor = processor;
    }

    // רשימת ההודעות (ללא גוף ההודעה, כדי שהרשימה תהיה קלה)
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] EmailStatus? status)
    {
        var query = _context.EmailOutbox.AsNoTracking().AsQueryable();

        if (status.HasValue)
            query = query.Where(m => m.Status == status.Value);

        var items = await query
            .OrderByDescending(m => m.Id)
            .Select(m => new
            {
                m.Id,
                m.ToEmail,
                m.Subject,
                m.Status,
                m.Attempts,
                m.LastError,
                m.CreatedAtUtc,
                m.SentAtUtc
            })
            .ToListAsync();

        return Ok(items);
    }

    // תצוגת הדוח כדף HTML (שימושי גם בלי הגדרת SMTP)
    [HttpGet("{id:int}/preview")]
    public async Task<IActionResult> Preview(int id)
    {
        var html = await _context.EmailOutbox
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => m.HtmlBody)
            .FirstOrDefaultAsync();

        if (html == null)
            return NotFound("ההודעה לא נמצאה.");

        return Content(html, "text/html; charset=utf-8");
    }

    // שליחה מיידית של ההודעות הממתינות
    [HttpPost("send-now")]
    public async Task<IActionResult> SendNow(CancellationToken ct)
    {
        var result = await _processor.ProcessPendingAsync(ct);
        return Ok(result);
    }

    // החזרת הודעה שנכשלה לתור
    [HttpPost("{id:int}/retry")]
    public async Task<IActionResult> Retry(int id)
    {
        var message = await _context.EmailOutbox.FirstOrDefaultAsync(m => m.Id == id);

        if (message == null)
            return NotFound("ההודעה לא נמצאה.");

        if (message.Status == EmailStatus.Sent)
            return BadRequest("ההודעה כבר נשלחה.");

        message.Status = EmailStatus.Pending;
        message.Attempts = 0;
        message.LastError = null;
        await _context.SaveChangesAsync();

        return Ok();
    }
}
